using LexiExtract;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;


namespace TarotType.Main
{
    public partial class MainWindow : Window
    {
        const int _gameLength = 60; // seconds

        const int _numberOfWordsInEachCall = 40; // More than a row can hold.

        // Far more than anyone types in one sitting. Only these are kept, because a whole list can have millions of words.
        const int _numberOfWordsToKeep = 20000;

        static readonly Brush _darkTheme = new SolidColorBrush(Color.FromRgb(0x1e, 0x1e, 0x1e));
        static readonly Brush _lightTheme = new SolidColorBrush(Color.FromRgb(0xf0, 0xec, 0xe4));

        // The languages of LexiExtract whose lists are written from right to left.
        static readonly HashSet<string> _rightToLeftLanguages = new HashSet<string>
        {
            "Arabic",
            "Hebrew",
            "Pashto",
            "Persian",
            "Sindhi",
            "Urdu",
            "Uyghur",
            "Yiddish"
        };

        readonly string _initialLanguge = "English";

        List<Label> _words1 = new List<Label>();
        List<Label> _words2 = new List<Label>();
        int _currentWord1Index;

        readonly DispatcherTimer _dispatcherTimer;

        int _numberOfWrongWords;
        int _numberOfTrueWords;
        int _numberOfKeyStroke;
        int _numberOfTrueKeyStroke;
        int _numberOfFalseKeyStroke;

        // The WPM is made of these: letters that are deleted again do not count.
        int _numberOfKeptKeyStroke; // In the finished words.
        int _numberOfKeptKeyStrokeInWord; // In the word that is being typed.
        bool _isImeKey;

        string[] _sourceWords = Array.Empty<string>();
        string? _currentLanguage; // The one that is chosen in the menu.
        string? _loadedLanguage; // The one that _sourceWords belongs to.

        bool _isLoading;
        bool _isClearing;

        int _second = _gameLength;
        int Second
        {
            get
            {
                return _second;
            }
            set
            {
                _second = value;
                lblTimer.Content = _second.ToString();
            }
        }


        public MainWindow()
        {
            InitializeComponent();

            _dispatcherTimer = new DispatcherTimer();
            _dispatcherTimer.Tick += dispatcherTimer_Tick;
            _dispatcherTimer.Interval = TimeSpan.FromSeconds(1);
        }

        private void tboxWrite_Loaded(object sender, RoutedEventArgs e)
        {
            cBoxLanguages.SelectedValue = _initialLanguge; // fires a selection changed event
        }

        private void dispatcherTimer_Tick(object? sender, EventArgs e)
        {
            Second--;

            if (Second == 0)
            {
                _dispatcherTimer.Stop();

                tboxWrite.IsEnabled = false;
                ResultWindow resultWindow = new ResultWindow(_numberOfWrongWords, _numberOfTrueWords, _numberOfKeyStroke, _numberOfTrueKeyStroke, _numberOfFalseKeyStroke, _numberOfKeptKeyStroke + _numberOfKeptKeyStrokeInWord);
                resultWindow.ShowDialog();
                tboxWrite.IsEnabled = true;

                RefreshGame();
            }
        }

        private void btnRefresh_Click(object sender, RoutedEventArgs e)
        {
            if (!_isLoading)
                RefreshGame();
        }

        private void tboxWrite_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_isClearing)
                return;

            if (!_dispatcherTimer.IsEnabled)
                _dispatcherTimer.Start();

            int added = e.Changes.Sum(change => change.AddedLength);
            int removed = e.Changes.Sum(change => change.RemovedLength);

            // The IME of Chinese, Japanese or Korean writes the letter again with every key. That is not a deletion.
            if (removed > 0 && !(added > 0 && _isImeKey))
            {
                int oldLength = tboxWrite.Text.Length - added + removed;
                _numberOfKeptKeyStrokeInWord = _numberOfKeptKeyStrokeInWord * (oldLength - removed) / oldLength;
            }

            Label lbl = _words1[_currentWord1Index];
            bool isRight = GetWord(lbl).StartsWith(Compose(tboxWrite.Text), StringComparison.Ordinal);
            lbl.Background = isRight ? Brushes.LightGray : Brushes.Red;

            if (added == 0)
                return; // Deleting is neither a right nor a wrong keystroke.

            _numberOfKeptKeyStrokeInWord++;
            _numberOfKeyStroke++;

            if (isRight)
                _numberOfTrueKeyStroke++;
            else
                _numberOfFalseKeyStroke++;
        }

        private void tboxWrite_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (_isLoading)
                return;

            _isImeKey = e.Key == Key.ImeProcessed;

            if (e.Key == Key.Escape)
            {
                RefreshGame();
            }
            else if (e.Key == Key.Space)
            {
                e.Handled = true; // A space only ends the word, it is never written into the text box.

                if (tboxWrite.Text != string.Empty)
                    FinishWord();
            }
        }

        private async void cBoxLanguages_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            string? language = cBoxLanguages.SelectedValue as string;
            _currentLanguage = language;

            if (language == null)
                return;

            if (language != _loadedLanguage)
            {
                SetLoading(true);

                try
                {
                    string[] words = await GetWordsAsync(language);

                    if (language != _currentLanguage)
                        return; // Another language has been chosen in the meantime.

                    _sourceWords = words;
                    _loadedLanguage = language;
                }
                catch (Exception error) when (error is HttpRequestException || error is TaskCanceledException)
                {
                    if (language != _currentLanguage)
                        return;

                    Mouse.OverrideCursor = null;
                    MessageBox.Show(this, $"The words for {language} could not be downloaded.\nPlease check your internet connection and choose a language again.", Title, MessageBoxButton.OK, MessageBoxImage.Warning);

                    cBoxLanguages.SelectedValue = _loadedLanguage; // Goes back to the words that are there. Fires this event again.
                    return;
                }
            }

            FlowDirection flowDirection = _rightToLeftLanguages.Contains(language) ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

            tboxWrite.FlowDirection = flowDirection;
            stckPanel1.FlowDirection = flowDirection;
            stckPanel2.FlowDirection = flowDirection;

            SetLoading(false);
            RefreshGame();

            if (popupSettings.IsOpen)
                ShowSavedLists();
        }

        private void btnTheme_Click(object sender, RoutedEventArgs e)
        {
            Background = btnTheme.IsChecked == true ? _lightTheme : _darkTheme;
        }

        private void btnSettings_Click(object sender, RoutedEventArgs e)
        {
            popupSettings.IsOpen = true;
        }

        private void popupSettings_Opened(object sender, EventArgs e)
        {
            btnSettings.IsHitTestVisible = false; // Otherwise a click on the button would close the settings and open them again.
            cBoxSaveLists.IsChecked = SavedLists.IsOn;
            ShowSavedLists();
            cBoxSaveLists.Focus();
        }

        private void popupSettings_Closed(object sender, EventArgs e)
        {
            btnSettings.IsHitTestVisible = true;

            if (!cBoxLanguages.IsDropDownOpen)
                tboxWrite.Focus();
        }

        private void popupSettings_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                popupSettings.IsOpen = false;
            }
        }

        private void cBoxSaveLists_Click(object sender, RoutedEventArgs e)
        {
            SavedLists.Turn(cBoxSaveLists.IsChecked == true);
            ShowSavedLists();
        }

        private void btnDeleteLists_Click(object sender, RoutedEventArgs e)
        {
            SavedLists.Delete();
            ShowSavedLists();
        }

        private void ShowSavedLists()
        {
            (int count, long size) = SavedLists.GetSize();

            double megabytes = Math.Ceiling(size / 1048576.0 * 10) / 10; // Rounded up, so that a small list is not shown as 0.0.

            tBlockSavedLists.Text = count == 0 ? "Nothing saved" : $"{count} saved, {megabytes:0.0} MB";
            btnDeleteLists.IsEnabled = count > 0;
        }


        private static async Task<string[]> GetWordsAsync(string language)
        {
            string[] words = await LexiExtractor.GetLanguage(language).GetAllWordsAsync();
            SavedLists.DeleteIfOff();
            words = words.GetRandomWords(Math.Min(words.Length, _numberOfWordsToKeep));

            // A space ends a word, so the ones that have a space in them cannot be typed. The Urdu list has many of these.
            return Array.FindAll(words, word => !word.Any(char.IsWhiteSpace));
        }

        private void SetLoading(bool isLoading)
        {
            _isLoading = isLoading;

            if (isLoading)
                _dispatcherTimer.Stop();

            tboxWrite.IsReadOnly = isLoading;
            btnRefresh.IsHitTestVisible = !isLoading;
            Mouse.OverrideCursor = isLoading ? Cursors.Wait : null;
        }

        private void RefreshGame()
        {
            tboxWrite.Focus();

            _dispatcherTimer.Stop();
            Second = _gameLength;

            _numberOfTrueWords = 0;
            _numberOfWrongWords = 0;
            _numberOfKeyStroke = 0;
            _numberOfTrueKeyStroke = 0;
            _numberOfFalseKeyStroke = 0;
            _numberOfKeptKeyStroke = 0;
            _numberOfKeptKeyStrokeInWord = 0;

            ClearTextBox();

            RefreshStack(stckPanel1, _words1);
            RefreshStack(stckPanel2, _words2);

            SetCurrentWord(0);
        }

        private void RefreshStack(StackPanel panel, List<Label> labels)
        {
            panel.Children.Clear();
            labels.Clear();

            Style style = (Style)FindResource("MainTextBlockTheme");
            double currentLength = 10;

            foreach (string word in _sourceWords.GetRandomWords(_numberOfWordsInEachCall))
            {
                Label lbl = new Label();
                lbl.Background = Brushes.Transparent;
                lbl.Content = word;
                lbl.Style = style;

                //Calculations in order not to break the size limit of stack panel.
                lbl.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));

                if (currentLength + lbl.DesiredSize.Width > stckPanel1.Width)
                {
                    if (labels.Count == 0)
                        continue; // The word is longer than the whole row.

                    break;
                }

                currentLength += lbl.DesiredSize.Width;
                labels.Add(lbl);
                panel.Children.Add(lbl);
            }
        }

        private void FinishWord()
        {
            Label lbl = _words1[_currentWord1Index];
            bool isCorrect = Compose(tboxWrite.Text) == GetWord(lbl);

            if (isCorrect)
                _numberOfTrueWords++;
            else
                _numberOfWrongWords++;

            lbl.Background = Brushes.Transparent;
            lbl.Foreground = isCorrect ? Brushes.Green : Brushes.Red;

            // The space is a keystroke as well.
            _numberOfKeyStroke++;
            _numberOfTrueKeyStroke++;
            _numberOfKeptKeyStroke += _numberOfKeptKeyStrokeInWord + 1;
            _numberOfKeptKeyStrokeInWord = 0;

            ClearTextBox();

            if (_currentWord1Index == _words1.Count - 1)
            {
                GetAnotherStack();
                SetCurrentWord(0);
            }
            else
                SetCurrentWord(_currentWord1Index + 1);
        }

        private void SetCurrentWord(int index)
        {
            _currentWord1Index = index;
            _words1[index].Background = Brushes.LightGray;
        }

        /// <summary>
        /// Moves the second row up and fills the second one with new words.
        /// </summary>
        private void GetAnotherStack()
        {
            stckPanel1.Children.Clear();
            stckPanel2.Children.Clear();

            (_words1, _words2) = (_words2, _words1);

            foreach (Label lbl in _words1)
                stckPanel1.Children.Add(lbl);

            RefreshStack(stckPanel2, _words2);
        }

        /// <summary>
        /// Empties the text box without counting it as a keystroke.
        /// </summary>
        private void ClearTextBox()
        {
            _isClearing = true;
            tboxWrite.Text = string.Empty;
            _isClearing = false;
        }

        private static string GetWord(Label lbl)
        {
            return Compose((string)lbl.Content);
        }

        /// <summary>
        /// Writes every letter together with its accent. Some keyboards type them apart, such as the Vietnamese one of Windows.
        /// </summary>
        private static string Compose(string text)
        {
            try
            {
                return text.Normalize();
            }
            catch (ArgumentException)
            {
                return text; // Half of a character, for example of an emoji.
            }
        }
    }
}
