using Frosty.Controls;
using System.Windows;
using System.Windows.Navigation;

namespace FrostyModManager
{
    public partial class PintWindow : FrostyWindow
    {
        private const string TipUrl = "https://streamlabs.com/darkness93_ttv/tip";

        public PintWindow()
        {
            InitializeComponent();
        }

        private void pintGlassButton_Click(object sender, RoutedEventArgs e)
        {
            System.Diagnostics.Process.Start(TipUrl);
        }

        private void hyperlink_RequestNavigate(object sender, RequestNavigateEventArgs e)
        {
            System.Diagnostics.Process.Start(e.Uri.ToString());
        }
    }
}
