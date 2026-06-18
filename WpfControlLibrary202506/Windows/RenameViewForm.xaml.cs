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
    /// Interaction logic for RenameViewForm.xaml
    /// </summary>
    public partial class RenameViewForm : Window
    {
        public string FindText => txt_Find.Text;
        public string ReplaceText => txt_Replace.Text;
        public string EndText => txt_EndNames.Text;

        public RenameViewForm(List<ViewInfos> viewInfos)
        {
            InitializeComponent();
            dataGrid_ViewNames.ItemsSource = viewInfos;
            txt_Find.Text = " - Dependent ";
            txt_Replace.Text = "_kw(";
            txt_EndNames.Text = ")";
        }

        private void Button_Apply(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }

        private void Button_Cancel(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void dataGrid_ViewNames_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {

        }
    }
    public class ViewInfos
    {
        public string ViewName { get; set; }
        public ElementId ViewId { get; set; }
        public string NewViewName { get; set; }
    }
}
