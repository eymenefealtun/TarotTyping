using System;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace TarotType.Main
{
  
    public partial class ResultWindow : Window
    {
        int _numberOfWrongWords;
        int _numberOfTrueWords;
        int _numberOfKeyStrokes;
        int _numberOfTrueKeyStroke;
        int _numberOfFalseKeyStroke;
        int _numberOfKeptKeyStroke;

        public ResultWindow(int numberOfWrongWords, int numberOfTrueWords, int numberOfKeyStrokes, int numberOfTrueKeyStroke, int numberOfFalseKeyStroke, int numberOfKeptKeyStroke)
        {

            InitializeComponent();

            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Owner = Application.Current.MainWindow;

            _numberOfWrongWords = numberOfWrongWords;
            _numberOfTrueWords = numberOfTrueWords;
            _numberOfKeyStrokes = numberOfKeyStrokes;
            _numberOfFalseKeyStroke = numberOfFalseKeyStroke;
            _numberOfTrueKeyStroke = numberOfTrueKeyStroke;
            _numberOfKeptKeyStroke = numberOfKeptKeyStroke;


            #region tBlockKeyStrokeResult
            Run run = new Run("( ");
            run.Foreground = Brushes.Black;
            tBlockKeyStrokeResult.Inlines.Add(run);

            run = new Run(_numberOfTrueKeyStroke.ToString());
            run.Foreground = Brushes.Green;
            tBlockKeyStrokeResult.Inlines.Add(run);

            run = new Run(" | ");
            run.Foreground = Brushes.Black;
            tBlockKeyStrokeResult.Inlines.Add(run);

            run = new Run(_numberOfFalseKeyStroke.ToString());
            run.Foreground = Brushes.Red;
            tBlockKeyStrokeResult.Inlines.Add(run);

            run = new Run(" )");
            run.Foreground = Brushes.Black;
            tBlockKeyStrokeResult.Inlines.Add(run);

            run = new Run(" " + _numberOfKeyStrokes.ToString());
            run.Foreground = Brushes.Black;
            tBlockKeyStrokeResult.Inlines.Add(run);
            #endregion


            // Every wrong word costs one word, but the results cannot be less than zero.
            int wpmResult = Math.Max(0, _numberOfKeptKeyStroke / 5 - _numberOfWrongWords);

            tBlockWpmResult.Text = wpmResult + " WPM";

            double accuracyResult = Math.Max(0, 100.0 * (_numberOfKeyStrokes - _numberOfWrongWords * 5) / (_numberOfKeyStrokes + _numberOfFalseKeyStroke));
            tBlockAccuracyResult.Text = String.Format("{0:0.00}", accuracyResult) + "%";

            tBlockFalseWordsResult.Text = _numberOfWrongWords.ToString();
            tBlockTrueWordsResult.Text = _numberOfTrueWords.ToString();
        }

        private void btnContinue_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
                this.Close();

        }
    }
}
