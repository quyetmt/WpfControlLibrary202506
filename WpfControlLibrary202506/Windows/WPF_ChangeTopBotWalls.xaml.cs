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
        public WPF_ChangeTopBotWalls(ExternalEvent externalEvent, RequestHandler_ChangeTopBotWalls handler_ChangeTopBotWalls, ExternalCommandData commandData, List<View> list_View)
        {
            InitializeComponent();
        }
    }
}
