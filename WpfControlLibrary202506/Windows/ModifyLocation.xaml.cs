using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Microsoft.Azure.Cosmos.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using WpfControlLibrary202506.Commands;
using Path = System.IO.Path;

namespace WpfControlLibrary202506.Windows
{
    /// <summary>
    /// Interaction logic for ModifyLocation.xaml
    /// </summary>
    public partial class ModifyLocation : Window
    {
        private ExternalEvent _externalEvent;//not change
        private RequestHandler_ModifyLocation _handler_ModifyLocation;
        private List<Element> _listElements = new List<Element>();
        public ModifyLocation(ExternalEvent externalEvent, RequestHandler_ModifyLocation handler_ModifyLocation, ExternalCommandData commandData)
        {
            InitializeComponent();
            _externalEvent = externalEvent;
            _handler_ModifyLocation = handler_ModifyLocation;
            _handler_ModifyLocation.CommandData = commandData;

            //Show form under Revit
            WindowInteropHelper helper = new WindowInteropHelper(this);
            IntPtr revitHandle = commandData.Application.MainWindowHandle;
            helper.Owner = revitHandle;
            ShowInTaskbar = true;

            //txt_XDir.Text = "ex_project";
            //txt_YDir.Text = "ey_project";

            txt_XDir.Text = "X方向_杭偏芯";
            txt_YDir.Text = "Y方向_杭偏芯";
            txt_Limit.Text = "2000";
        }

        private void selectElements_Click(object sender, RoutedEventArgs e)
        {
            _handler_ModifyLocation.Request_ModifyLocation.Make(RequestId_ModifyLocation.SelectModel);
            _handler_ModifyLocation.list_Elements = _listElements;
            _externalEvent.Raise();
        }

        private void txt_XDir_TextChanged(object sender, TextChangedEventArgs e)
        {

        }

        private void txt_YDir_TextChanged(object sender, TextChangedEventArgs e)
        {

        }

        private void Button_Click_Apply(object sender, RoutedEventArgs e)
        {
            _handler_ModifyLocation.Request_ModifyLocation.Make(RequestId_ModifyLocation.Modify);
            _externalEvent.Raise();
        }

        private void Button_Click_Cancel(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void txt_Limit_TextChanged(object sender, TextChangedEventArgs e)
        {

        }
    }
}
