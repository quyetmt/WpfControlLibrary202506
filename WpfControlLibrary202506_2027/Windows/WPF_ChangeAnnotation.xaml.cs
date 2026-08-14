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
    /// Interaction logic for WPF_ChangeAnnotation.xaml
    /// </summary>
    public partial class WPF_ChangeAnnotation : Window
    {
        private ExternalEvent _externalEvent;
        private RequestHandler _handler;

        public WPF_ChangeAnnotation(ExternalEvent externalEvent, RequestHandler handler, ExternalCommandData commandData, List<Revision> cloudTypes)
        {
            InitializeComponent();
            _externalEvent = externalEvent;
            _handler = handler;
            _handler.CommandData = commandData;

            //Show form under Revit
            WindowInteropHelper helper = new WindowInteropHelper(this);
            IntPtr revitHandle = commandData.Application.MainWindowHandle;
            helper.Owner = revitHandle;
            ShowInTaskbar = true;
            //WindowStartupLocation = WindowStartupLocation.CenterOwner;

            RevisionCombo.ItemsSource = cloudTypes;
            RevisionCombo.DisplayMemberPath = "Name";
            RevisionCombo.SelectedIndex = 0;

        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            _handler.Request.Make(RequestId.SelectFramingTag);
            _externalEvent.Raise();
        }

        private void Button_Click_2(object sender, RoutedEventArgs e)
        {
            _handler.Request.Make(RequestId.CloudFramingTagError);
            _externalEvent.Raise();
        }

        private void ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var cbb = RevisionCombo.SelectedItem;
            _handler.SelectedRevisionCloudType = (Revision)cbb;
            _externalEvent.Raise();
        }
    }
}
