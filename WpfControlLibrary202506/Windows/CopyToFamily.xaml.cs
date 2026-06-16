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
    /// Interaction logic for CopyToFamily.xaml
    /// </summary>
    public partial class CopyToFamily : Window
    {
        private ExternalEvent _externalEvent;//not change
        private RequestHandler_CopyToFamily _handler_CopyToFamily;
        private List<Element> _listElements = new List<Element>();
        public CopyToFamily(ExternalEvent externalEvent, RequestHandler_CopyToFamily handler_CopyToFamily, ExternalCommandData commandData)
        {
            InitializeComponent();
            InitializeComponent();
            _externalEvent = externalEvent;
            _handler_CopyToFamily = handler_CopyToFamily;
            _handler_CopyToFamily.CommandData = commandData;

            //Show form under Revit
            WindowInteropHelper helper = new WindowInteropHelper(this);
            IntPtr revitHandle = commandData.Application.MainWindowHandle;
            helper.Owner = revitHandle;
            ShowInTaskbar = true;

            //Get family template
            //string templatePath = @"C:\ProgramData\Autodesk\RVT 2024\Family Templates\English\Metric Generic Model.rft";
            //Autodesk.Revit.DB.Document famDoc = app.Application.NewFamilyDocument(templatePath);
            string templateFolder = @"C:\ProgramData\Autodesk\RVT 2022\Family Templates\English";
            List<string> list_Templates = Directory.GetFiles(templateFolder, "*.rft", SearchOption.AllDirectories).ToList();
            select_FamilyTemplate.ItemsSource = list_Templates;

            //selectFamilyTemplate.SelectedIndex = 15;
            foreach (string file in list_Templates)
            {
                string name = Path.GetFileName(file);
                if (name == "Metric Generic Model.rft")
                {
                    select_FamilyTemplate.SelectedItem = file;
                    break;
                }
            }
        }

        private void pickModelInPlace_Click(object sender, RoutedEventArgs e)
        {
            _handler_CopyToFamily.Request_CopyToFamily.Make(RequestId_CopyToFamily.SelectModel);
            _handler_CopyToFamily.list_Elements = _listElements;
            _externalEvent.Raise();
        }

        private void txt_FamilyName_TextChanged(object sender, TextChangedEventArgs e)
        {

        }

        private void select_FamilyTemplate_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {

        }

        private void Button_Click_Apply(object sender, RoutedEventArgs e)
        {
            _handler_CopyToFamily.Request_CopyToFamily.Make(RequestId_CopyToFamily.Convert);
            _externalEvent.Raise();
        }

        private void Button_Click_Cancel(object sender, RoutedEventArgs e)
        {
            Close();
        }

        // method to update textbox
        public void Set_FamilyName(string text)
        {
            txt_FamilyName.Text = text;
        }
    }
}
