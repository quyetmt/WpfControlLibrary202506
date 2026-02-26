using Autodesk.Revit.Creation;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System;
using System.Collections.Generic;
using System.ComponentModel;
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
using System.Windows.Shapes;
using WpfControlLibrary202506.Commands;

namespace WpfControlLibrary202506.Windows
{
    /// <summary>
    /// Interaction logic for WPF_ChangeTopBotWalls.xaml
    /// </summary>
    public partial class WPF_ChangeTopBotWalls : Window
    {
        private ExternalEvent _externalEvent;//not change
        private RequestHandler_ChangeTopBotWalls _handler;
        private List<Wall> _ListWalls_Selected = new List<Wall>();
        public WPF_ChangeTopBotWalls(ExternalEvent externalEvent, RequestHandler_ChangeTopBotWalls handler_ChangeTopBotWalls, ExternalCommandData commandData, List<Workset> workset_Floors, List<Workset> workset_Walls)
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

            checkBox_Top.IsChecked = false;
            checkBox_Bot.IsChecked = false;
            checkBox_Edit.IsChecked = false;

            WorksetFloorsCombo.ItemsSource = workset_Floors;
            WorksetFloorsCombo.DisplayMemberPath = "Name";
            WorksetFloorsCombo.SelectedIndex = 0;

            WorksetWallsCombo.ItemsSource = workset_Walls;
            WorksetWallsCombo.DisplayMemberPath = "Name";
            WorksetWallsCombo.SelectedIndex = 0;
        }

        private void Button_Click_Cancel(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void Button_Click_Apply(object sender, RoutedEventArgs e)
        {
            _handler.Request_ChangeTopBotWalls.Make(RequestId_ChangeTopBotWalls.ChangeTopBotWalls);
            _handler.checkBox_Top = (bool)checkBox_Top.IsChecked;
            _handler.checkBox_Bot = (bool)checkBox_Bot.IsChecked;
            _handler.checkBox_Edit = (bool)checkBox_Edit.IsChecked;
            _externalEvent.Raise();
        }

        private void checkBox_Top_Checked(object sender, RoutedEventArgs e)
        {
            //_handler.checkBox_Top = (bool)checkBox_Top.IsChecked;
            //_externalEvent.Raise();
        }

        private void checkBox_Bot_Checked(object sender, RoutedEventArgs e)
        {
            //_handler.checkBox_Bot = (bool)checkBox_Bot.IsChecked;
            //_externalEvent.Raise();
        }

        private void WorksetFloorsCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var cbb = WorksetFloorsCombo.SelectedItem;
            _handler.SelectedWorksetFloor = (Workset)cbb;
            _externalEvent.Raise();
        }

        private void WorksetWallsCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var cbb = WorksetWallsCombo.SelectedItem;
            _handler.SelectedWorksetWall = (Workset)cbb;
            _externalEvent.Raise();
        }

        private void SelectWalls_Click(object sender, RoutedEventArgs e)
        {
            _handler.Request_ChangeTopBotWalls.Make(RequestId_ChangeTopBotWalls.SelectWalls);
            _handler.ListWalls_Selected = _ListWalls_Selected;
            _externalEvent.Raise();
        }

        private void checkBox_Edit_Checked(object sender, RoutedEventArgs e)
        {

        }
    }
}
