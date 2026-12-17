using Frosty.Controls;
using System.Windows.Navigation;

namespace FrostyModManager
{
    /// <summary>
    /// Interaction logic for BrandingWindow.xaml
    /// </summary>
    public partial class BrandingWindow : FrostyWindow
    {
        public BrandingWindow()
        {
            InitializeComponent();
        }

        private void hyperlink_RequestNavigate(object sender, RequestNavigateEventArgs e)
        {
            System.Diagnostics.Process.Start(e.Uri.ToString());
        }
    }
}
