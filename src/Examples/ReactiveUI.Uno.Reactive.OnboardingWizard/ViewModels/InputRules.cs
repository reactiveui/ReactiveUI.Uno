// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace ReactiveUI.Uno.Reactive.OnboardingWizard.ViewModels;

/// <summary>Holds the format rules the wizard steps share.</summary>
internal static partial class InputRules
{
    /// <summary>Stores the largest team size the wizard accepts.</summary>
    internal const int MaximumTeamSize = 500;

    /// <summary>Stores the largest team the free plan allows.</summary>
    internal const int FreePlanSeatLimit = 5;

    /// <summary>Stores the number of password checks a strong password passes.</summary>
    internal const int StrongPasswordScore = 4;

    /// <summary>Stores the shortest accepted name.</summary>
    private const int MinimumNameLength = 2;

    /// <summary>Stores the shortest accepted password.</summary>
    private const int MinimumPasswordLength = 12;

    /// <summary>Stores the shortest card number.</summary>
    private const int MinimumCardDigits = 13;

    /// <summary>Stores the longest card number.</summary>
    private const int MaximumCardDigits = 19;

    /// <summary>Stores the longest workspace address.</summary>
    private const int MaximumSlugLength = 30;

    /// <summary>Stores the number base of card digits.</summary>
    private const int DigitBase = 10;

    /// <summary>Stores the factor the Luhn checksum applies to every second digit.</summary>
    private const int LuhnFactor = 2;

    /// <summary>Stores the first year of the century a two digit year belongs to.</summary>
    private const int CenturyStart = 2000;

    /// <summary>Stores the highest month number.</summary>
    private const int MonthsInYear = 12;

    /// <summary>Stores the shortest security code.</summary>
    private const int MinimumSecurityCodeLength = 3;

    /// <summary>Stores the longest security code.</summary>
    private const int MaximumSecurityCodeLength = 4;

    /// <summary>Checks that a name has enough characters.</summary>
    /// <param name="value">The name.</param>
    /// <returns><see langword="true"/> when the name is long enough.</returns>
    internal static bool IsName(string? value) => value is not null && value.Trim().Length >= MinimumNameLength;

    /// <summary>Checks that an email address has a plausible shape.</summary>
    /// <param name="value">The email address.</param>
    /// <returns><see langword="true"/> when the address looks valid.</returns>
    internal static bool IsEmail(string? value) => value is not null && EmailPattern().IsMatch(value.Trim());

    /// <summary>Checks that a workspace address uses only lower case letters, digits and inner hyphens.</summary>
    /// <param name="value">The workspace address.</param>
    /// <returns><see langword="true"/> when the address is well formed.</returns>
    internal static bool IsSlug(string? value) => value is not null && SlugPattern().IsMatch(value);

    /// <summary>Turns a company name into a workspace address.</summary>
    /// <param name="value">The company name.</param>
    /// <returns>The suggested address.</returns>
    internal static string Slugify(string? value)
    {
        var dashed = NonAddressCharacters().Replace((value ?? string.Empty).ToLowerInvariant(), "-").Trim('-');
        return dashed.Length > MaximumSlugLength ? dashed[..MaximumSlugLength].TrimEnd('-') : dashed;
    }

    /// <summary>Counts how many password checks pass: length, upper case, lower case and a digit.</summary>
    /// <param name="value">The password.</param>
    /// <returns>A score from zero to four.</returns>
    internal static int PasswordScore(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return 0;
        }

        var score = value.Length >= MinimumPasswordLength ? 1 : 0;
        score += value.Any(char.IsUpper) ? 1 : 0;
        score += value.Any(char.IsLower) ? 1 : 0;
        score += value.Any(char.IsDigit) ? 1 : 0;
        return score;
    }

    /// <summary>Compares two passwords in constant time.</summary>
    /// <param name="first">The first password.</param>
    /// <param name="second">The second password.</param>
    /// <returns><see langword="true"/> when both are the same.</returns>
    internal static bool SameSecret(string? first, string? second) =>
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(first ?? string.Empty), Encoding.UTF8.GetBytes(second ?? string.Empty));

    /// <summary>Checks a card number with the Luhn checksum.</summary>
    /// <param name="value">The card number, with or without spaces.</param>
    /// <returns><see langword="true"/> when the number passes the checksum.</returns>
    internal static bool IsCardNumber(string? value)
    {
        var digits = (value ?? string.Empty).Where(char.IsDigit).Select(static character => character - '0').ToArray();
        if (digits.Length is < MinimumCardDigits or > MaximumCardDigits)
        {
            return false;
        }

        // Starting from the last digit, every second digit is doubled. A doubled digit above nine loses nine.
        var sum = 0;
        var doubleIt = false;
        for (var index = digits.Length - 1; index >= 0; index--)
        {
            var digit = doubleIt ? digits[index] * LuhnFactor : digits[index];
            sum += digit >= DigitBase ? digit - DigitBase + 1 : digit;
            doubleIt = !doubleIt;
        }

        return sum % DigitBase == 0;
    }

    /// <summary>Checks that a month and year such as 08/29 is not in the past.</summary>
    /// <param name="value">The expiry text.</param>
    /// <param name="now">The current time.</param>
    /// <returns><see langword="true"/> when the card has not expired.</returns>
    internal static bool IsExpiry(string? value, DateTimeOffset now)
    {
        var match = ExpiryPattern().Match(value ?? string.Empty);
        if (!match.Success)
        {
            return false;
        }

        var month = int.Parse(match.Groups["month"].Value, CultureInfo.InvariantCulture);
        var year = CenturyStart + int.Parse(match.Groups["year"].Value, CultureInfo.InvariantCulture);
        return month is >= 1 and <= MonthsInYear && (year > now.Year || (year == now.Year && month >= now.Month));
    }

    /// <summary>Checks that a security code has three or four digits.</summary>
    /// <param name="value">The security code.</param>
    /// <returns><see langword="true"/> when the code has a valid shape.</returns>
    internal static bool IsSecurityCode(string? value) =>
        value is not null && value.Length is >= MinimumSecurityCodeLength and <= MaximumSecurityCodeLength && value.All(char.IsDigit);

    /// <summary>Gets the pattern an email address must match.</summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.CultureInvariant)]
    private static partial Regex EmailPattern();

    /// <summary>Gets the pattern a workspace address must match.</summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex("^[a-z0-9][a-z0-9-]{1,28}[a-z0-9]$", RegexOptions.CultureInvariant)]
    private static partial Regex SlugPattern();

    /// <summary>Gets the pattern that finds characters a workspace address cannot contain.</summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex("[^a-z0-9]+", RegexOptions.CultureInvariant)]
    private static partial Regex NonAddressCharacters();

    /// <summary>Gets the pattern an expiry such as 08/29 must match.</summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex(@"^(?<month>\d{2})/(?<year>\d{2})$", RegexOptions.CultureInvariant)]
    private static partial Regex ExpiryPattern();
}
