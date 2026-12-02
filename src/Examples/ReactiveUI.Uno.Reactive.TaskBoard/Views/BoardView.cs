// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI.Uno.Reactive.TaskBoard.ViewModels;

namespace ReactiveUI.Uno.Reactive.TaskBoard.Views;

/// <summary>Displays the team board with its filters, columns, workload and activity feed.</summary>
[System.Diagnostics.DebuggerDisplay("BoardView: {SummaryText}")]
public sealed partial class BoardView : BoardViewBase
{
    /// <summary>Stores the page padding.</summary>
    private const double PagePadding = 16;

    /// <summary>Stores the width of the side panel.</summary>
    private const double SidePanelWidth = 280;

    /// <summary>Stores the title font size.</summary>
    private const double HeadlineSize = 22;

    /// <summary>Stores the width of the search boxes.</summary>
    private const double SearchWidth = 220;

    /// <summary>Stores the width of the filter combo boxes.</summary>
    private const double ComboWidth = 150;

    /// <summary>Stores the index of the toolbar row.</summary>
    private const int ToolbarRow = 1;

    /// <summary>Stores the index of the board row.</summary>
    private const int BoardRow = 2;

    /// <summary>Stores the index of the footer row.</summary>
    private const int FooterRow = 3;

    /// <summary>Stores the size of the loading ring.</summary>
    private const double RingSize = 20;

    /// <summary>Stores the resource key of the workload row template.</summary>
    private const string WorkloadTemplateKey = "WorkloadRowTemplate";

    /// <summary>Stores the corner radius of the side panels.</summary>
    private const double PanelCornerRadius = 8;

    /// <summary>Stores the space between the header lines.</summary>
    private const double HeaderSpacing = 2;

    /// <summary>Initializes a new instance of the <see cref="BoardView"/> class.</summary>
    public BoardView()
    {
        BuildLayout();

        _ = this.WhenActivated(disposables =>
        {
            ShowColumns(disposables);

            BindDisplay(disposables);
            BindFilters(disposables);
            BindCommands(disposables);
        });
    }

    /// <summary>Gets the summary text.</summary>
    internal TextBlock SummaryText { get; } = Palette.CreateText(Palette.BodySize, false, Palette.Muted);

    /// <summary>Gets the status text.</summary>
    internal TextBlock StatusText { get; } = Palette.CreateText(Palette.BodySize, false, Palette.Text);

    /// <summary>Gets the search box.</summary>
    internal TextBox SearchBox { get; } = new() { PlaceholderText = "Search title, person or number", Width = SearchWidth };

    /// <summary>Gets the assignee filter.</summary>
    internal ComboBox AssigneeBox { get; } = new() { Width = ComboWidth };

    /// <summary>Gets the sort selector.</summary>
    internal ComboBox SortBox { get; } = new() { Width = ComboWidth };

    /// <summary>Gets the blocked-only switch.</summary>
    internal ToggleSwitch BlockedSwitch { get; } = new() { OnContent = "Blocked only", OffContent = "All cards" };

    /// <summary>Gets the offline switch.</summary>
    internal ToggleSwitch OfflineSwitch { get; } = new() { OnContent = "Offline", OffContent = "Online" };

    /// <summary>Gets the clear filters button.</summary>
    internal Button ClearButton { get; } = new() { Content = "Clear filters" };

    /// <summary>Gets the reload button.</summary>
    internal Button ReloadButton { get; } = new() { Content = "Reload" };

    /// <summary>Gets the teammate-edit button.</summary>
    internal Button LagButton { get; } = new() { Content = "Teammate edits a card" };

    /// <summary>Gets the new card title box.</summary>
    internal TextBox NewCardBox { get; } = new() { PlaceholderText = "New card title", Width = SearchWidth };

    /// <summary>Gets the add card button.</summary>
    internal Button AddButton { get; } = new() { Content = "Add to backlog" };

    /// <summary>Gets the loading indicator.</summary>
    internal ProgressRing LoadingRing { get; } = new() { Width = RingSize, Height = RingSize, IsActive = false };

    /// <summary>Gets the workload list.</summary>
    internal ItemsControl WorkloadList { get; } = new() { ItemTemplate = (DataTemplate)Application.Current.Resources[WorkloadTemplateKey] };

    /// <summary>Gets the activity list.</summary>
    internal ItemsControl ActivityList { get; } = new();

    /// <summary>Gets the grid that hosts the columns.</summary>
    private Grid ColumnGrid { get; } = new() { ColumnSpacing = Palette.Spacing };

    /// <summary>Builds a titled side panel.</summary>
    /// <param name="title">The panel title.</param>
    /// <param name="content">The panel content.</param>
    /// <returns>The panel.</returns>
    private static Border BuildPanel(string title, UIElement content)
    {
        var heading = Palette.CreateText(Palette.BodySize + 1, true, Palette.Text);
        heading.Text = title;

        var stack = new StackPanel { Spacing = Palette.Spacing };
        stack.Children.Add(heading);
        stack.Children.Add(content);

        return new() { Background = Palette.Panel, BorderBrush = Palette.Border, BorderThickness = new(1), CornerRadius = new(PanelCornerRadius), Padding = new(Palette.Spacing), Child = stack };
    }

    /// <summary>Shows a dialog that asks how to resolve a conflicting move.</summary>
    /// <param name="context">The interaction context.</param>
    /// <returns>A task that completes when the person chose.</returns>
    private async Task ShowConflictDialogAsync(IInteractionContext<ConflictRequest, ConflictChoice> context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var request = context.Input;
        var message = $"{request.AuthorName} moved \"{request.Title}\" to {request.TheirStatus} while you moved it to {request.WantedStatus}. Keep theirs or apply yours?";
        var dialog = new ContentDialog
        {
            XamlRoot = XamlRoot,
            Title = "Somebody changed this card",
            Content = message,
            PrimaryButtonText = "Apply my move",
            SecondaryButtonText = "Keep theirs",
            DefaultButton = ContentDialogButton.Secondary,
        };

        var result = await dialog.ShowAsync();
        context.SetOutput(result == ContentDialogResult.Primary ? ConflictChoice.ApplyMine : ConflictChoice.KeepTheirs);
    }

    /// <summary>Binds the read-only parts of the view.</summary>
    /// <param name="disposables">The activation scope.</param>
    private void BindDisplay(ContainerDisposable disposables)
    {
        _ = this.OneWayBind(ViewModel, static vm => vm.SummaryText, static view => view.SummaryText.Text).DisposeWith(disposables);
        _ = this.OneWayBind(ViewModel, static vm => vm.StatusMessage, static view => view.StatusText.Text).DisposeWith(disposables);
        _ = this.OneWayBind(ViewModel, static vm => vm.IsLoading, static view => view.LoadingRing.IsActive).DisposeWith(disposables);
        _ = this.OneWayBind(ViewModel, static vm => vm.Workloads, static view => view.WorkloadList.ItemsSource).DisposeWith(disposables);
        _ = this.OneWayBind(ViewModel, static vm => vm.Activity, static view => view.ActivityList.ItemsSource).DisposeWith(disposables);
        _ = this.OneWayBind(ViewModel, static vm => vm.AssigneeChoices, static view => view.AssigneeBox.ItemsSource).DisposeWith(disposables);
        _ = this.OneWayBind(ViewModel, static vm => vm.SortModes, static view => view.SortBox.ItemsSource).DisposeWith(disposables);
    }

    /// <summary>Binds the controls that edit the filters, the sort order and the new card.</summary>
    /// <param name="disposables">The activation scope.</param>
    private void BindFilters(ContainerDisposable disposables)
    {
        _ = this.Bind(ViewModel, static vm => vm.SearchText, static view => view.SearchBox.Text).DisposeWith(disposables);
        _ = this.Bind(ViewModel, static vm => vm.NewCardTitle, static view => view.NewCardBox.Text).DisposeWith(disposables);
        _ = this.Bind(ViewModel, static vm => vm.ShowBlockedOnly, static view => view.BlockedSwitch.IsOn).DisposeWith(disposables);
        _ = this.Bind(ViewModel, static vm => vm.IsOffline, static view => view.OfflineSwitch.IsOn).DisposeWith(disposables);
        _ = this.Bind(
            ViewModel,
            static vm => vm.SelectedAssignee,
            static view => view.AssigneeBox.SelectedItem,
            static choice => choice,
            static item => (AssigneeFilter)item!).DisposeWith(disposables);
        _ = this.Bind(
            ViewModel,
            static vm => vm.SortMode,
            static view => view.SortBox.SelectedItem,
            static mode => mode,
            static item => (BoardSortMode)item!).DisposeWith(disposables);
    }

    /// <summary>Binds the buttons and the conflict dialog.</summary>
    /// <param name="disposables">The activation scope.</param>
    private void BindCommands(ContainerDisposable disposables)
    {
        _ = this.BindCommand(ViewModel, static vm => vm.ClearFilters, static view => view.ClearButton).DisposeWith(disposables);
        _ = this.BindCommand(ViewModel, static vm => vm.Load, static view => view.ReloadButton).DisposeWith(disposables);
        _ = this.BindCommand(ViewModel, static vm => vm.SimulateLag, static view => view.LagButton).DisposeWith(disposables);
        _ = this.BindCommand(ViewModel, static vm => vm.AddCard, static view => view.AddButton).DisposeWith(disposables);
        _ = this.BindInteraction(ViewModel, static vm => vm.ConfirmConflict, ShowConflictDialogAsync).DisposeWith(disposables);
    }

    /// <summary>Builds the board layout.</summary>
    private void BuildLayout()
    {
        var root = new Grid { Background = Palette.Page, Padding = new(PagePadding), RowSpacing = Palette.Spacing };
        root.RowDefinitions.Add(new() { Height = GridLength.Auto });
        root.RowDefinitions.Add(new() { Height = GridLength.Auto });
        root.RowDefinitions.Add(new() { Height = new(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new() { Height = GridLength.Auto });

        var title = Palette.CreateText(HeadlineSize, true, Palette.Text);
        title.Text = "Sprint 42  |  Platform team";
        var header = new StackPanel { Spacing = HeaderSpacing };
        header.Children.Add(title);
        header.Children.Add(SummaryText);
        root.Children.Add(header);

        var toolbar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Palette.Spacing };
        toolbar.Children.Add(SearchBox);
        toolbar.Children.Add(AssigneeBox);
        toolbar.Children.Add(SortBox);
        toolbar.Children.Add(BlockedSwitch);
        toolbar.Children.Add(ClearButton);
        toolbar.Children.Add(ReloadButton);
        toolbar.Children.Add(LagButton);
        toolbar.Children.Add(OfflineSwitch);
        toolbar.Children.Add(LoadingRing);
        Grid.SetRow(toolbar, ToolbarRow);
        root.Children.Add(toolbar);

        var body = new Grid { ColumnSpacing = Palette.Spacing };
        body.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) });
        body.ColumnDefinitions.Add(new() { Width = new(SidePanelWidth) });
        body.Children.Add(ColumnGrid);

        var side = new StackPanel { Spacing = Palette.Spacing };
        side.Children.Add(BuildPanel("Workload", WorkloadList));
        side.Children.Add(BuildPanel("Activity", ActivityList));
        var sideScroll = new ScrollViewer { Content = side };
        Grid.SetColumn(sideScroll, 1);
        body.Children.Add(sideScroll);
        Grid.SetRow(body, BoardRow);
        root.Children.Add(body);

        var footer = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Palette.Spacing };
        footer.Children.Add(NewCardBox);
        footer.Children.Add(AddButton);
        footer.Children.Add(StatusText);
        Grid.SetRow(footer, FooterRow);
        root.Children.Add(footer);

        Content = root;
    }

    /// <summary>Creates one column view per board column for as long as the view is active.</summary>
    /// <param name="disposables">The activation scope.</param>
    private void ShowColumns(ContainerDisposable disposables)
    {
        if (ViewModel is not { } viewModel)
        {
            return;
        }

        for (var index = 0; index < viewModel.Columns.Count; index++)
        {
            ColumnGrid.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) });
            var column = new BoardColumnView { ViewModel = viewModel.Columns[index] };
            Grid.SetColumn(column, index);
            ColumnGrid.Children.Add(column);
        }

        disposables.Add(Disposable.Create(
            ColumnGrid,
            static grid =>
            {
                grid.Children.Clear();
                grid.ColumnDefinitions.Clear();
            }));
    }
}
