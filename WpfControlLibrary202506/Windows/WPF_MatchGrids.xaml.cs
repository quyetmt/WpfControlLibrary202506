using Autodesk.Revit.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using WpfControlLibrary202506.Commands;
using System.Windows.Interop;
using Autodesk.Revit.Creation;
using Autodesk.Revit.DB;

namespace WpfControlLibrary202506.Windows
{
    /// <summary>
    /// Interaction logic for WPF_MatchGrids.xaml
    /// </summary>
    public partial class WPF_MatchGrids : Window
    {
        private ExternalEvent _externalEvent;//not change
        private RequestHandler_MatchGrids _handler;
        public WPF_MatchGrids(ExternalEvent externalEvent, RequestHandler_MatchGrids handler_MatchGrids, ExternalCommandData commandData, List<Element> views)
        {
            InitializeComponent();
            _externalEvent = externalEvent;
            _handler = handler_MatchGrids;
            _handler.CommandData = commandData;

            //Show form under Revit
            WindowInteropHelper helper = new WindowInteropHelper(this);
            IntPtr revitHandle = commandData.Application.MainWindowHandle;
            helper.Owner = revitHandle;
            ShowInTaskbar = true;
            //WindowStartupLocation = WindowStartupLocation.CenterOwner;

            List<String> viewNames = new List<String>();
            foreach (Element element in views)
            {
                viewNames.Add(element.Name);
            }

            dataGrid_ViewSelected.ItemsSource = viewNames;
        }

        private void Button_Click_Apply(object sender, RoutedEventArgs e)
        {
            _handler.Request_MatchGrids.Make(RequestId_MatchGrids.MatchGrids);//change
            _externalEvent.Raise();
        }

        private void Button_Click_Cancel(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void DataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var dataGrid1 = dataGrid_ViewSelected.ItemsSource;
            _handler.SelectedView = (View)dataGrid1;
            _externalEvent.Raise();
        }
    }
}
