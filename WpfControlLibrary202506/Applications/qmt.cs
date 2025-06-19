using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using System.Xml.Linq;
using System.Collections;
using System.Net.Sockets;
using Autodesk.Revit.DB.IFC;
using Autodesk.Revit.UI.Events;
using System.Reflection;
using System.Windows.Media.Imaging;
using System.Windows.Media;
using System.Drawing;
using System.IO;
using System.Windows.Controls;

namespace WpfControlLibrary202506.Applications
{
    internal class qmt : IExternalApplication
    {
        public Result OnStartup(UIControlledApplication application)
        {
            //Creating tab name is qmtran
            string nametab = "qmtran_ARC";
            string namepanel1 = "App Created by Quyet";
            application.CreateRibbonTab(nametab);

            //Creating the bitimages
            BitmapSource bt1image = BitmapFrame.Create(Assembly.GetExecutingAssembly().GetManifestResourceStream("WpfControlLibrary202506.Resources.MoveTextDimensions-32.png"));

            //Creating panel name is "App Created by Quyet"
            RibbonPanel panel1 = application.CreateRibbonPanel(nametab, namepanel1);

            //Creating button
            PushButtonData button1 = new PushButtonData("btnButton1", "Change" + Environment.NewLine + "Annotation", Assembly.GetExecutingAssembly().Location, "WpfControlLibrary202506.Commands.ModelessCommand");
            button1.ToolTip = "Automatically change type of Framing Tags follow Framily of Framing";
            button1.LongDescription = "Please select Framing Tags";
            //Add icon for button
            button1.LargeImage = bt1image;            

            //Add button to panel
            PushButton btn1 = panel1.AddItem(button1) as PushButton;

            //Creating line vertical between two button
            panel1.AddSeparator();

            return Result.Succeeded;
        }

        public Result OnShutdown(UIControlledApplication application)
        {
            return Result.Succeeded;
        }
    }
}
