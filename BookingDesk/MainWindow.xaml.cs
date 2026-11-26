using System.Globalization;
using System.Windows;
using System.Windows.Markup;

namespace BookingDesk;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Language = XmlLanguage.GetLanguage(CultureInfo.CurrentCulture.IetfLanguageTag);
    }
}
