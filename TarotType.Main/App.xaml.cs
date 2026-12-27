using LexiExtract;
using System.Windows;

namespace TarotType.Main
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            // Saves the word lists on this computer, so that the next start does not download them again.
            LexiExtractor.UseCache();

            base.OnStartup(e);
        }
    }
}
