using SherlockHolmes.Sources;

using System.Windows;

namespace SherlockHolmes
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            DataContext = new MainViewModel();
        }
    }
}