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
    /// Interaction logic for WPF_ChangeTopBotWalls.xaml
    /// </summary>
    public partial class WPF_ChangeTopBotWalls : Window
    {
        private ExternalEvent _externalEvent;//not change
        private RequestHandler_ChangeTopBotWalls _handler;
        public WPF_ChangeTopBotWalls(ExternalEvent externalEvent, RequestHandler_ChangeTopBotWalls handler_ChangeTopBotWalls, ExternalCommandData commandData, List<Workset> list_WsWall)
        {
            InitializeComponent();
            _externalEvent = externalEvent;
            _handler = handler_ChangeTopBotWalls;
            _handler.CommandData = commandData;

            //Show form under Revit
            WindowInteropHelper helper = new WindowInteropHelper(this);
            IntPtr revitHandle = commandData.Application.MainWindowHandle;
            helper.Owner = revitHandle;
            ShowInTaskbar = true;

            checkBox_Top.IsChecked = true;
            checkBox_Bot.IsChecked = true;

            WorksetWallsCombo.ItemsSource = list_WsWall;
            WorksetWallsCombo.DisplayMemberPath = "Name";
            WorksetWallsCombo.SelectedIndex = 0;
        }

        private void Button_Click_Cancel(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void Button_Click_Apply(object sender, RoutedEventArgs e)
        {

        }

        private void checkBox_Top_Checked(object sender, RoutedEventArgs e)
        {

        }

        private void checkBox_Bot_Checked(object sender, RoutedEventArgs e)
        {

        }

        private void WorksetFloorsCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {

        }

        private void WorksetWallsCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var cbb = WorksetWallsCombo.SelectedItem;
            _handler.SelectedWorksetWall = (Workset)cbb;
            _externalEvent.Raise();
        }
    }
}
