// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Serialization;
using System.Text;
using CsCheck;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace ReactiveUI.Uno.Tests.Storage;

/// <summary>Property tests for the persisted state header parser.</summary>
public partial class WinRTAppDataDriverTests
{
    /// <summary>The longest generated hostile string.</summary>
    private const int MaxHostileLength = 40;

    /// <summary>The marker prefix that guarantees a generated type name is not blank.</summary>
    private const string TypeNamePrefix = "T";

    /// <summary>The byte order mark character.</summary>
    private const char ByteOrderMark = (char)0xFEFF;

    /// <summary>The first printable character used for generated state text.</summary>
    private const char FirstStateTextChar = ' ';

    /// <summary>The last character below the surrogate range used for generated state text.</summary>
    private const char LastStateTextChar = (char)0xD7FF;

    /// <summary>Generates hostile strings biased toward line breaks, byte order marks, whitespace and surrogates.</summary>
    private static readonly Gen<string> HostileGen = Gen
        .OneOf('\n', '\r', ByteOrderMark, ' ', '\t', '\u00A0', '\u2003', 'a', '<', '\uD800', '\uDC00', 'Z')
        .Array[0, MaxHostileLength]
        .Select(static chars => new string(chars));

    /// <summary>Generates strings made only of whitespace characters, including carriage returns.</summary>
    private static readonly Gen<string> BlankGen = Gen
        .OneOf(' ', '\t', '\r', '\u00A0', '\u2000', '\u2003', '\u200A')
        .Array[0, MaxHostileLength]
        .Select(static chars => new string(chars));

    /// <summary>Generates type names that are not blank, contain no line feed and do not end in a carriage return.</summary>
    private static readonly Gen<string> TypeNameGen = HostileGen.Select(static text =>
        $"{TypeNamePrefix}{text.Replace("\n", string.Empty, StringComparison.Ordinal)}".TrimEnd('\r'));

    /// <summary>Generates payloads that may hold any line breaks.</summary>
    private static readonly Gen<string> PayloadGen = HostileGen;

    /// <summary>Generates text that survives an XML round trip.</summary>
    private static readonly Gen<string> StateTextGen = Gen.Char[FirstStateTextChar, LastStateTextChar].Array[0, MaxHostileLength]
        .Select(static chars => new string(chars));

    /// <summary>Parses any string and either returns a header or throws only the documented exception.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task ParseXmlishState_AnyString_ReturnsOrThrowsInvalidDataOnly() =>
        await Assert.That(static () => HostileGen.Sample(static text =>
        {
            _ = ParseOrNull(text);
            return true;
        })).ThrowsNothing();

    /// <summary>Throws InvalidDataException for any content that has no line feed.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task ParseXmlishState_NoLineFeed_ThrowsInvalidData() =>
        await Assert.That(static () => HostileGen.Sample(static text =>
        {
            var content = text.Replace("\n", string.Empty, StringComparison.Ordinal);
            return ParseOrNull(content) is null;
        })).ThrowsNothing();

    /// <summary>Matches a model that splits at the first line feed and trims carriage returns and byte order marks.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task ParseXmlishState_AnyContent_MatchesSplitModel() =>
        await Assert.That(static () => HostileGen.Sample(static text =>
        {
            var actual = ParseOrNull(text);
            var expected = ModelParse(text);
            return actual == expected;
        })).ThrowsNothing();

    /// <summary>Round-trips a type name and payload joined by a line feed or any number of carriage returns and a line feed.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task ParseXmlishState_JoinedHeaderAndPayload_RoundTrips() =>
        await Assert.That(static () => Gen.Select(TypeNameGen, PayloadGen, Gen.Int[0, 3]).Sample(static triple =>
        {
            var (typeName, payload, carriageReturns) = triple;
            var content = $"{typeName}{new string('\r', carriageReturns)}\n{payload}";
            return ParseOrNull(content) == (typeName, payload);
        })).ThrowsNothing();

    /// <summary>Rebuilds the original content from the parsed header and payload when the header had no trailing carriage return.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task ParseXmlishState_SuccessfulParse_ReconstructsContent() =>
        await Assert.That(static () => Gen.Select(TypeNameGen, PayloadGen).Sample(static pair =>
        {
            var content = $"{pair.Item1}\n{pair.Item2}";
            var parsed = ParseOrNull(content);
            return parsed is { } result && $"{result.TypeName}\n{result.Xml}" == content;
        })).ThrowsNothing();

    /// <summary>Rejects every header made only of whitespace.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task ParseXmlishState_WhitespaceOnlyHeader_ThrowsInvalidData() =>
        await Assert.That(static () => Gen.Select(BlankGen, PayloadGen).Sample(static pair =>
            ParseOrNull($"{pair.Item1}\n{pair.Item2}") is null)).ThrowsNothing();

    /// <summary>Resolves the saved type and reads the saved object back from bytes written the way SaveState writes them.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task ParseXmlishState_SavedBytes_ResolvesTypeAndReadsObjectBack() =>
        await Assert.That(static () => Gen.Select(StateTextGen, Gen.Int).Sample(static pair =>
        {
            var state = new TestState { Name = pair.Item1, Value = pair.Item2 };
            var content = Encoding.UTF8.GetString(SaveBytes(state));

            var (typeName, xml) = WinRTAppDataDriverUnsafe.ParseXmlishState(content);
            var type = Type.GetType(typeName, throwOnError: false);
            if (type != typeof(TestState))
            {
                return false;
            }

            var loaded = (TestState?)new DataContractSerializer(type)
                .ReadObject(new MemoryStream(Encoding.UTF8.GetBytes(xml)));
            return loaded is not null && loaded.Name == state.Name && loaded.Value == state.Value;
        })).ThrowsNothing();

    /// <summary>Builds the persisted bytes the same way SaveState does, without application storage.</summary>
    /// <param name="state">The state to persist.</param>
    /// <returns>The persisted bytes.</returns>
    private static byte[] SaveBytes(TestState state)
    {
        using var ms = new MemoryStream();
        using var writer = new StreamWriter(ms, Encoding.UTF8);
        writer.WriteLine(state.GetType().AssemblyQualifiedName);
        writer.Flush();

        new DataContractSerializer(state.GetType()).WriteObject(ms, state);
        return ms.ToArray();
    }

    /// <summary>Parses the content and maps the documented exception to <see langword="null"/>.</summary>
    /// <param name="content">The persisted content.</param>
    /// <returns>The parsed header and payload, or <see langword="null"/> when the content is rejected.</returns>
    private static (string TypeName, string Xml)? ParseOrNull(string content)
    {
        try
        {
            return WinRTAppDataDriverUnsafe.ParseXmlishState(content);
        }
        catch (InvalidDataException)
        {
            return null;
        }
    }

    /// <summary>Models the parser for a given content string.</summary>
    /// <param name="content">The persisted content.</param>
    /// <returns>The expected header and payload, or <see langword="null"/> when the content must be rejected.</returns>
    private static (string TypeName, string Xml)? ModelParse(string content)
    {
        var index = content.IndexOf('\n');
        if (index < 0)
        {
            return null;
        }

        var header = content[..index].TrimEnd('\r').TrimStart(ByteOrderMark);
        return string.IsNullOrWhiteSpace(header) ? null : (header, content[(index + 1)..]);
    }
}
