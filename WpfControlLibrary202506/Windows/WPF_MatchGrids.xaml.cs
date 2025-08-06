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
        private ICollectionView _collectionView;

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

            List<String> viewNames = new List<String>();
            //DataTable table = new DataTable();
            table.Columns.Add("View Type", typeof(string));
            table.Columns.Add("View Name", typeof(string));
            //table.Columns.Add("View Id", typeof(ElementId));

            foreach (View view in list_View)
            {
                table.Rows.Add(view.ViewType, view.Name);
            }
            //dataGrid_ViewSelected.ItemsSource = table.DefaultView;
            //dataGrid_ViewTarget.ItemsSource = table.DefaultView;

            // Set up CollectionView for filtering
            _collectionView = CollectionViewSource.GetDefaultView(table);
            dataGrid_ViewSelected.ItemsSource = _collectionView;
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

        }

        private void DataGrid_SelectionChanged_Target(object sender, SelectionChangedEventArgs e)
        {

        }

        private void sourceView_TextChanged(object sender, TextChangedEventArgs e)
        {
            string text = sourceView.Text.Trim().ToLower();

            //foreach (DataRowView rowView in dataGrid_ViewSelected.ItemsSource)
            //{
            //    string viewName = rowView["View Name"].ToString().ToLower();
            //    if (viewName.Contains(text))
            //    {
            //        dataGrid_ViewSelected.ScrollIntoView(rowView);
            //        break;
            //    }
            //}

            //dataGrid_ViewSelected.ItemsSource = _collectionView;
            _collectionView.Filter = item =>
            {
                var data = item as YourData;
                return data._ViewName.ToLower().Contains(text);
            };
            _collectionView.Refresh();
        }

        public class YourData
        {
            public string _ViewName { get; set; }
        }

        private void targetView_TextChanged(object sender, TextChangedEventArgs e)
        {
            string text = targetView.Text.Trim().ToLower();

            foreach (DataRowView rowView in dataGrid_ViewTarget.ItemsSource)
            {
                string viewName = rowView["View Name"].ToString().ToLower();
                if (viewName.Contains(text))
                {
                    dataGrid_ViewTarget.ScrollIntoView(rowView);
                    break;
                }
            }
        }
    }
}
