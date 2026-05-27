using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Microsoft.Azure.Cosmos.Linq;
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
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using WpfControlLibrary202506.Commands;

namespace WpfControlLibrary202506.Windows
{
    /// <summary>
    /// Interaction logic for ConvertToFamily.xaml
    /// </summary>
    public partial class ConvertToFamily : Window
    {
        private ExternalEvent _externalEvent;//not change
        private RequestHandler_ConvertToFamily _handler_ConvertToFamily;
        private List<Element> _listElements = new List<Element>();

        public ConvertToFamily(ExternalEvent externalEvent, RequestHandler_ConvertToFamily handler_ConvertToFamily, ExternalCommandData commandData)
        {
            InitializeComponent();
            _externalEvent = externalEvent;
            _handler_ConvertToFamily = handler_ConvertToFamily;
            _handler_ConvertToFamily.CommandData = commandData;

            //Show form under Revit
            WindowInteropHelper helper = new WindowInteropHelper(this);
            IntPtr revitHandle = commandData.Application.MainWindowHandle;
            helper.Owner = revitHandle;
            ShowInTaskbar = true;
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            _handler_ConvertToFamily.Request_ConvertToFamily.Make(RequestId_ConvertToFamily.SelectModel);
            _handler_ConvertToFamily.list_Elements = _listElements;
            _externalEvent.Raise();
        }

        private void Button_Click_Apply(object sender, RoutedEventArgs e)
        {
            _handler_ConvertToFamily.Request_ConvertToFamily.Make(RequestId_ConvertToFamily.Convert);
            _externalEvent.Raise();
        }

        private void Button_Click_Cancel(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void txtFamilyName_TextChanged(object sender, TextChangedEventArgs e)
        {

        }

        // method to update textbox
        public void SetFamilyName(string text)
        {
            txtFamilyName.Text = text;
        }
    }
}
