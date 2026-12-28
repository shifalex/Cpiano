using GestureSample.Maui.Handlers;
using GestureSample.Maui.Models;
using GestureSample.Views.Tests;

namespace GestureSample.Maui.Views;

public static class NumberPracticePage
{
    private static string Activity(bool partition) => partition ? "Partition with history" : "Quantity";
    private static string FeedbackKey(bool partition) => partition ? "feedback_blind_default_v2" : "feedback_quantity_v2";
    private static string ProgressKey(bool partition) => partition ? "visibleSuccesses" : "visibleSuccesses_quantity_v2";
    private static string PreviousKey(bool partition) => partition ? "previous" : "previous_quantity_default_on_v3";
    private static string Key(bool partition) =>
        $"number_practice_v1_{LanguagePreferences.UserId?.ToString("D") ?? "guest"}_{(partition ? "partition" : "quantity")}_";

    private static NumberPracticeOptions Load(bool partition, string key) => new()
    {
        IsPartition = partition,
        ParallelInput = Preferences.Default.Get(key + (partition ? "parallel" : "parallel_async_default_v2"), partition),
        ContinueFromPrevious = Preferences.Default.Get(key + PreviousKey(partition), !partition),
        Minimum = Math.Clamp(Preferences.Default.Get(key + "minimum", 1), 1, 10),
        Maximum = Math.Clamp(Preferences.Default.Get(key + "maximum", 10), 1, 10),
        Selection = (NumberSelection)Math.Clamp(Preferences.Default.Get(key + "selection", 0), 0, 2),
        AllowZeroPart = Preferences.Default.Get(key + "zero", true),
        CountSwappedOnce = Preferences.Default.Get(key + "commutative", true),
        Feedback = (NumberFeedbackMode)Math.Clamp(Preferences.Default.Get(key + FeedbackKey(partition),
            partition ? (int)NumberFeedbackMode.Blind : (int)NumberFeedbackMode.Automatic), 0, 2)
    };

    public static Page Create(bool partition)
    {
        string key = Key(partition);
        NumberPracticeOptions options = Load(partition, key);
        if (!options.Choices().Any())
            options = new NumberPracticeOptions { IsPartition = partition, ContinueFromPrevious = !partition, ParallelInput = partition,
                Feedback = partition ? NumberFeedbackMode.Blind : NumberFeedbackMode.Automatic };
        return CreateExercise(options, key);
    }

    private static Page CreateSettings(bool partition, string key, Page? previous)
    {
        NumberPracticeOptions saved = Load(partition, key);
        var page = new ContentPage
        {
            Title = AppLanguage.Text(Activity(partition)),
            BackgroundColor = Color.FromArgb("#F7F8FC"),
            FlowDirection = LanguagePreferences.Get() == InterfaceLanguage.Hebrew
                ? FlowDirection.RightToLeft : FlowDirection.LeftToRight
        };
        var content = new VerticalStackLayout { Padding = 20, Spacing = 14, MaximumWidthRequest = 720 };
        void Caption(string text) => content.Add(new Label { Text = AppLanguage.Text(text), TextColor = Colors.Black, FontSize = 16 });
        Picker Choose(string label, string id, string[] choices, int selected)
        {
            Caption(label);
            var picker = new Picker { AutomationId = id, ItemsSource = choices.Select(text => AppLanguage.Text(text)).ToArray(), SelectedIndex = selected };
            content.Add(picker);
            return picker;
        }
        Switch Toggle(string label, string id, bool value)
        {
            var toggle = new Switch { AutomationId = id, IsToggled = value };
            var row = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
            row.Add(new Label { Text = AppLanguage.Text(label), TextColor = Colors.Black, VerticalOptions = LayoutOptions.Center }, 0);
            row.Add(toggle, 1);
            content.Add(row);
            return toggle;
        }

        Caption(partition
            ? "Each side has five keys and represents one part. Find a new partition each time."
            : "Make the requested quantity. Any arrangement of keys is accepted.");
        content.Add(new StageNavigationSettingsView(Activity(partition)));
        var input = Choose("Input", "NumberInputMode", new[] { "Parallel · hold keys together", "One by one · tap keys to change them" }, saved.ParallelInput ? 0 : 1);
        var previousKeys = Toggle(partition ? "Start from the previous editable pattern" : "From number to number", "NumberPreviousPattern", saved.ContinueFromPrevious);
        if (!partition) Caption("Start from the previous editable pattern");
        var minimum = Choose("Smallest target number", "NumberMinimum", Enumerable.Range(1, 10).Select(n => n.ToString()).ToArray(), saved.Minimum - 1);
        var maximum = Choose("Largest target number", "NumberMaximum", Enumerable.Range(1, 10).Select(n => n.ToString()).ToArray(), saved.Maximum - 1);
        var selection = Choose("Allowed target numbers", "NumberSelection", new[] { "All numbers", "Even numbers", "Odd numbers" }, (int)saved.Selection);
        Switch? zero = null, commutative = null;
        if (partition)
        {
            zero = Toggle("Allow an empty part (zero)", "NumberAllowZero", saved.AllowZeroPart);
            commutative = Toggle("Count swapped parts as the same partition", "NumberCommutativity", saved.CountSwappedOnce);
        }
        var feedback = Choose("Live number feedback", "NumberFeedbackMode",
            new[] { "Blind after 3 visible successes", "Keep numbers visible", "Start blind" }, (int)saved.Feedback);
        Caption("Blind hides the live count, while the target and history stay visible. Once automatic blind mode starts, mistakes do not reveal the count.");
        bool restartVisible = false;
        var reset = new Button { Text = AppLanguage.Text("Restart with 3 visible attempts"), AutomationId = "NumberRestartVisible" };
        reset.Clicked += (_, _) => { restartVisible = true; feedback.SelectedIndex = 0; reset.IsEnabled = false; };
        content.Add(reset);
        var error = new Label { TextColor = Colors.DarkRed, IsVisible = false, AutomationId = "NumberSettingsError" };
        content.Add(error);
        var start = new Button { Text = AppLanguage.Text("Apply"), AutomationId = "NumberStartPractice" };
        bool opening = false;
        start.Clicked += async (_, _) =>
        {
            if (opening) return;
            var options = new NumberPracticeOptions
            {
                IsPartition = partition,
                ParallelInput = input.SelectedIndex == 0,
                ContinueFromPrevious = previousKeys.IsToggled,
                Minimum = minimum.SelectedIndex + 1,
                Maximum = maximum.SelectedIndex + 1,
                Selection = (NumberSelection)selection.SelectedIndex,
                AllowZeroPart = zero?.IsToggled ?? true,
                CountSwappedOnce = commutative?.IsToggled ?? true,
                Feedback = (NumberFeedbackMode)feedback.SelectedIndex
            };
            if (!options.Choices().Any())
            {
                error.Text = AppLanguage.Text("Choose a range with at least one allowed number and partition.");
                error.IsVisible = true;
                return;
            }
            opening = true;
            try
            {
                Preferences.Default.Set(key + (partition ? "parallel" : "parallel_async_default_v2"), options.ParallelInput);
                Preferences.Default.Set(key + PreviousKey(partition), options.ContinueFromPrevious);
                Preferences.Default.Set(key + "minimum", options.Minimum);
                Preferences.Default.Set(key + "maximum", options.Maximum);
                Preferences.Default.Set(key + "selection", (int)options.Selection);
                Preferences.Default.Set(key + "zero", options.AllowZeroPart);
                Preferences.Default.Set(key + "commutative", options.CountSwappedOnce);
                Preferences.Default.Set(key + FeedbackKey(partition), (int)options.Feedback);
                if (restartVisible) Preferences.Default.Set(key + ProgressKey(partition), 0);
                Page exercise = CreateExercise(options, key);
                if (previous == null)
                {
                    await page.Navigation.PushAsync(exercise, animated: false);
                    page.Navigation.RemovePage(page);
                }
                else
                {
                    page.Navigation.InsertPageBefore(exercise, previous);
                    page.Navigation.RemovePage(previous);
                    await page.Navigation.PopAsync(animated: false);
                }
            }
            finally { opening = false; }
        };
        content.Add(start);
        page.Content = new ScrollView { Content = content };
        return page;
    }

    private static Page CreateExercise(NumberPracticeOptions options, string key)
    {
        var first = options.Choices().First();
        var config = new GameConfig
        {
            GameName = Activity(options.IsPartition),
            NumberPractice = options,
            UIQuestionType = UIQuestionType.OneText,
            VariableTypes = VariableTypes.TwoNoSum,
            MinAddend = options.IsPartition && !options.AllowZeroPart ? 1 : 0,
            MaxAddend = 10,
            MinSum = options.Minimum,
            MaxSum = options.Maximum,
            DefaultTriad = new PPWObject(first.First, first.Second, first.Total),
            IsHistory = options.IsPartition,
            IsHistorySymetrical = options.IsPartition && options.CountSwappedOnce,
            FromNumToNum = options.ContinueFromPrevious,
            NumberOfTasksToWin = -1,
            NumberOfMistakesToLose = -1,
            SecondsTillNextExercise = 1,
            KeyboardConfig = new KeyboardConfig
            {
                SyncType = options.ParallelInput ? SyncType.Sync : SyncType.None,
                KeysInRow = options.KeyCount,
                TextBoxesQuantity = options.IsPartition ? 3 : 1,
                WithoutZero = false,
                SecondsPressingToAnswer = 2
            }
        };
        var progress = new NumberBlindProgress(options.Feedback, Preferences.Default.Get(key + ProgressKey(options.IsPartition), 0));
        var page = new SimpleViewCellsPage(config);
        var status = new ToolbarItem { AutomationId = "NumberBlindProgress" };
        void Refresh()
        {
            page.SetNumberPracticeFeedbackVisible(!progress.IsBlind);
            status.Text = progress.IsBlind ? AppLanguage.Text("Blind")
                : options.Feedback == NumberFeedbackMode.Automatic
                    ? $"{AppLanguage.Text("Visible")} · {progress.VisibleSuccesses}/3"
                    : AppLanguage.Text("Visible");
        }
        Refresh();
        page.ToolbarItems.Add(status);
        bool moving = false;
        page.NumberPracticeSettingsRequestedAsync = async () =>
        {
            if (moving) return;
            moving = true;
            try { await page.Navigation.PushAsync(CreateSettings(options.IsPartition, key, page)); }
            finally { moving = false; }
        };
        page.PracticeAttemptCompletedAsync = correct =>
        {
            progress.RecordAttempt(correct);
            Preferences.Default.Set(key + ProgressKey(options.IsPartition), progress.VisibleSuccesses);
            Refresh();
            return Task.FromResult(false);
        };
        return page;
    }
}
