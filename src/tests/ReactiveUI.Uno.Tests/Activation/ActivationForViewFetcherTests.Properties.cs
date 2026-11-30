// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace ReactiveUI.Uno.Tests.Activation;

/// <summary>Property tests for the activation view affinity and the non-element activation path.</summary>
public partial class ActivationForViewFetcherTests
{
    /// <summary>The types the affinity is tried against.</summary>
    private static readonly Type[] TypePool =
    [
        typeof(object),
        typeof(string),
        typeof(int),
        typeof(int[]),
        typeof(List<>),
        typeof(IDisposable),
        typeof(DependencyObject),
        typeof(UIElement),
        typeof(FrameworkElement),
        typeof(Control),
        typeof(ContentControl),
        typeof(Button),
        typeof(Grid),
        typeof(Page),
        typeof(PlainView),
    ];

    /// <summary>Returns the framework element affinity exactly for framework element types and zero otherwise.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task GetAffinityForView_AnyType_IsTenExactlyForFrameworkElements() =>
        await Assert.That(() => Gen.OneOf(TypePool).Sample(type =>
        {
            var expected = typeof(FrameworkElement).IsAssignableFrom(type) ? ExpectedAffinity : 0;
            return _sut.GetAffinityForView(type) == expected && _sut.GetAffinityForView(type) == expected;
        })).ThrowsNothing();

    /// <summary>Completes immediately without values for a view that is not a framework element.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task GetActivationForView_NonFrameworkElement_CompletesWithoutValues() =>
        await Assert.That(() => Gen.Int[1, ExpectedAffinity].Sample(subscriptions =>
        {
            var view = new PlainView();
            for (var i = 0; i < subscriptions; i++)
            {
                var observer = new RecordingObserver();
                using var handle = _sut.GetActivationForView(view).Subscribe(observer);
                if (observer.Values != 0 || !observer.Completed)
                {
                    return false;
                }
            }

            return true;
        })).ThrowsNothing();

    /// <summary>A view that is not a framework element.</summary>
    private sealed class PlainView : IActivatableView;

    /// <summary>Records how many values arrive and whether the sequence completes.</summary>
    private sealed class RecordingObserver : IObserver<bool>
    {
        /// <summary>Gets the number of values received.</summary>
        public int Values { get; private set; }

        /// <summary>Gets a value indicating whether the sequence completed.</summary>
        public bool Completed { get; private set; }

        /// <inheritdoc/>
        public void OnNext(bool value) => Values++;

        /// <inheritdoc/>
        public void OnError(Exception error) => Values = -1;

        /// <inheritdoc/>
        public void OnCompleted() => Completed = true;
    }
}
