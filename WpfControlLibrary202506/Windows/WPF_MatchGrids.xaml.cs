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
        public WPF_MatchGrids(ExternalEvent externalEvent, RequestHandler_MatchGrids handler_MatchGrids, ExternalCommandData commandData)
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
        }

        private void Button_Click_SourceView(object sender, RoutedEventArgs e)
        {
            _handler.Request_MatchGrids.Make(RequestId_MatchGrids.MatchGrids);//change
            _externalEvent.Raise();
        }

        private void Button_Click_TargetViews(object sender, RoutedEventArgs e)
        {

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
    }
}
