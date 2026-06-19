using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Microsoft.Azure.Cosmos.Linq;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Forms;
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
        private List<ViewInfos> _viewInfos;

        public RenameViewForm(List<ViewInfos> viewInfos)
        {
            InitializeComponent();
            _viewInfos = viewInfos;

            txt_Find.Text = " - Dependent ";
            txt_Replace.Text = "_kw(";
            txt_EndNames.Text = ")";

            dataGrid_ViewNames.ItemsSource = _viewInfos;

            UpdatePreview();

            //foreach (var item in viewInfos)
            //{
            //    var NewName = item.ViewName.Replace(FindText, ReplaceText) + EndText;
            //    item.NewViewName = NewName;
            //}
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
            foreach (var item in _viewInfos)
            {
                var NewName = item.ViewName.Replace(FindText, ReplaceText) + EndText;
                item.NewViewName = NewName;
            }
        }

        private void UpdatePreview()
        {
            string find = txt_Find.Text;
            string replace = txt_Replace.Text;
            string end = txt_EndNames.Text;

            foreach (var item in _viewInfos)
            {
                string newName = item.ViewName;

                if (!string.IsNullOrEmpty(find))
                {
                    newName = newName.Replace(find, replace);
                }

                if (!string.IsNullOrEmpty(end))
                {
                    newName += end;
                }

                item.NewViewName = newName;
            }
        }

        private void txt_Find_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_viewInfos == null)
                return;
            UpdatePreview();
        }

        private void txt_Replace_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_viewInfos == null)
                return;
            UpdatePreview();
        }

        private void txt_EndNames_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_viewInfos == null)
                return;
            UpdatePreview();
        }
    }
    public class ViewInfos : INotifyPropertyChanged
    {
        public string ViewName { get; set; }
        public ElementId ViewId { get; set; }

        private string _newViewName;
        public string NewViewName
        {
            get => _newViewName;
            set
            {
                if (_newViewName == value)
                    return;

                _newViewName = value;

                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(NewViewName)));
            }
        }
        public event PropertyChangedEventHandler PropertyChanged;
    }
}
