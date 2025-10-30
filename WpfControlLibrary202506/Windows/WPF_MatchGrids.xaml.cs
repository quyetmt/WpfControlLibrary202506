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
using System.Data;
using System.Collections.ObjectModel;
using System.ComponentModel;
using Microsoft.Azure.Cosmos.Linq;

namespace WpfControlLibrary202506.Windows
{
    /// <summary>
    /// Interaction logic for WPF_MatchGrids.xaml
    /// </summary>
    public partial class WPF_MatchGrids : Window
    {
        private ExternalEvent _externalEvent;//not change
        private RequestHandler_MatchGrids _handler;
        private DataTable table = new DataTable();
        private ICollectionView _sourceViewCollection;
        private ICollectionView _targetViewCollection;

        public WPF_MatchGrids(ExternalEvent externalEvent, RequestHandler_MatchGrids handler_MatchGrids, ExternalCommandData commandData, List<View> list_View)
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

            //List<String> viewNames = new List<String>();
            ////DataTable table = new DataTable();
            //table.Columns.Add("View Type", typeof(string));
            //table.Columns.Add("View Name", typeof(string));
            ////table.Columns.Add("View Id", typeof(ElementId));

            //foreach (View view in list_View)
            //{
            //    table.Rows.Add(view.ViewType, view.Name);
            //}
            //dataGrid_ViewSelected.ItemsSource = table.DefaultView;
            //dataGrid_ViewTarget.ItemsSource = table.DefaultView;

            // Setup collection view selected
            _sourceViewCollection = CollectionViewSource.GetDefaultView(list_View);
            dataGrid_ViewSelected.ItemsSource = _sourceViewCollection;

            //Creating new list for view
            List <View> list_targetView = new List<View>();
            list_targetView = list_View
                .OrderBy(v => v.ViewType.ToString()) //Sort by View Type and then sort by Name
                .ThenBy(v => v.Name)
                .ToList();
            // Setup collection view target
            _targetViewCollection = CollectionViewSource.GetDefaultView(list_targetView);
            dataGrid_ViewTarget.ItemsSource = _targetViewCollection;

            checkCopyDims.IsChecked = false;
        }

        private void Button_Click_Apply(object sender, RoutedEventArgs e)
        {
            _handler.Request_MatchGrids.Make(RequestId_MatchGrids.MatchGrids);//change
            _handler.CopyDimensions = (bool)checkCopyDims.IsChecked;
            _externalEvent.Raise();
        }

        private void Button_Click_Cancel(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void DataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            foreach (DataGridColumn column in dataGrid_ViewSelected.Columns)
            {
                if (column.Header.ToString() != "ViewType" && column.Header.ToString() != "Name")
                {
                    column.Visibility = System.Windows.Visibility.Collapsed;
                }
            }

            //Select view
            var view_Selected = dataGrid_ViewSelected.SelectedItem;
            _handler.ViewSelected = (View)view_Selected;
            _externalEvent.Raise();
        }

        //[Obsolete]
        //private void DataGrid_SelectionChanged_Target(object sender, SelectionChangedEventArgs e)
        //{
        //    foreach (DataGridColumn column in dataGrid_ViewTarget.Columns)
        //    {
        //        if (column.Header.ToString() != "ViewType" && column.Header.ToString() != "Name")
        //        {
        //            column.Visibility = System.Windows.Visibility.Collapsed;
        //        }
        //    }

        //    //Creating list View by select datagrid
        //    List<View> view_Targets = new List<View>();
        //    foreach(var item in dataGrid_ViewTarget.SelectedItems)
        //    {
        //        view_Targets.Add((View)item);
        //    }
        //    _handler.ViewTargets = (List<View>)view_Targets;
        //    _externalEvent.Raise();
        //}

        // Add this new event handler in your code-behind file
        private void DataGrid_SelectionChanged_Target_New(object sender, SelectionChangedEventArgs e)
        {
            foreach (DataGridColumn column in dataGrid_ViewTarget.Columns)
            {
                if (column.Header.ToString() != "ViewType" && column.Header.ToString() != "Name")
                {
                    column.Visibility = System.Windows.Visibility.Collapsed;
                }
            }

            //Creating list View by select datagrid
            List<View> view_Targets = new List<View>();
            foreach(var item in dataGrid_ViewTarget.SelectedItems)
            {
                view_Targets.Add((View)item);
            }
            _handler.ViewTargets = (List<View>)view_Targets;
            _externalEvent.Raise();
        }

        private void sourceView_TextChanged(object sender, TextChangedEventArgs e)
        {
            string searchText = sourceView.Text.ToLower();

            _sourceViewCollection.Filter = item =>
            {
                View view = item as View;
                return view != null && view.Name.ToLower().Contains(searchText);
            };
            _sourceViewCollection.Refresh();

        }


        private void targetView_TextChanged(object sender, TextChangedEventArgs e)
        {
            string searchText = targetView.Text.ToLower();

            _targetViewCollection.Filter = item =>
            {
                View view = item as View;
                return view != null && view.Name.ToLower().Contains(searchText);
            };
            _targetViewCollection.Refresh();
        }

        private void CheckBox_Checked(object sender, RoutedEventArgs e)
        {
            //_handler.CopyDimensions = (bool)checkCopyDims.IsChecked;
            //_externalEvent.Raise();
        }
    }
}
