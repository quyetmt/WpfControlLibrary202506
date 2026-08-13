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
    public class qmt : IExternalApplication
    {
        //public Result OnStartup(UIControlledApplication application)
        //{
        //    //Creating tab name is qmtran
        //    string nametab = "qmtran_ARC";
        //    string namepanel_Drawing = "ARC drawing";
        //    string namepanel_LayoutDrawing = "Layout Drawing";
        //    string namepanel_Model = "Modeling";

        //    try
        //    {
        //        application.CreateRibbonTab(nametab);
        //    }
        //    catch { }

        //    //application.CreateRibbonTab(nametab);

        //    //Creating the bitimages
        //    BitmapSource bt1image = BitmapFrame.Create(Assembly.GetExecutingAssembly().GetManifestResourceStream("WpfControlLibrary202506.Resources.MoveTextDimensions-32.png"));
        //    BitmapSource bitimage_MatchGrids = BitmapFrame.Create(Assembly.GetExecutingAssembly().GetManifestResourceStream("WpfControlLibrary202506.Resources.MatchGrid_30.png"));
        //    BitmapSource bitimage_ChangeTopBotWalls = BitmapFrame.Create(Assembly.GetExecutingAssembly().GetManifestResourceStream("WpfControlLibrary202506.Resources.ChangeTopBotWalls.png"));
        //    BitmapSource bitimage_ConvertToFamily = BitmapFrame.Create(Assembly.GetExecutingAssembly().GetManifestResourceStream("WpfControlLibrary202506.Resources.ConvertToFamilyRevit.png"));
        //    BitmapSource bitimage_CopyToFamily = BitmapFrame.Create(Assembly.GetExecutingAssembly().GetManifestResourceStream("WpfControlLibrary202506.Resources.TestCodes.png"));
        //    BitmapSource bitimage_RenameViews = BitmapFrame.Create(Assembly.GetExecutingAssembly().GetManifestResourceStream("WpfControlLibrary202506.Resources.Rename.png"));
        //    BitmapSource bitimage_ModifyLocation = BitmapFrame.Create(Assembly.GetExecutingAssembly().GetManifestResourceStream("WpfControlLibrary202506.Resources.ModifyLocation.png"));

        //    //Creating panel name is "App Created by Quyet"
        //    RibbonPanel panel_Drawing = application.CreateRibbonPanel(nametab, namepanel_Drawing);
        //    RibbonPanel panel_LayoutDrawing = application.CreateRibbonPanel(nametab, namepanel_LayoutDrawing);
        //    RibbonPanel panel_Modeling = application.CreateRibbonPanel(nametab, namepanel_Model);

        //    //Creating button
        //    PushButtonData button1 = new PushButtonData("btnButton1", "Change" + Environment.NewLine + "Annotation", Assembly.GetExecutingAssembly().Location, "WpfControlLibrary202506.Commands.ModelessCommand");
        //    button1.ToolTip = "Automatically change type of Framing Tags follow Framily of Framing";
        //    button1.LongDescription = "Please select Framing Tags";
        //    //Add icon for button
        //    button1.LargeImage = bt1image;

        //    //Creating button
        //    PushButtonData button_MatchGrids = new PushButtonData("button_MatchGrids", "Match Grids", Assembly.GetExecutingAssembly().Location, "WpfControlLibrary202506.Commands.MatchGrids");
        //    button_MatchGrids.ToolTip = "Match grids display from one view to all other view selected views.";
        //    button_MatchGrids.LongDescription = "Please select Views in Project Browser.";
        //    //Add icon for button
        //    button_MatchGrids.LargeImage = bitimage_MatchGrids;

        //    //Creating button
        //    PushButtonData button_ChangeTopBotWalls = new PushButtonData("button_ChangeTopBotWalls", "Change" + Environment.NewLine + "Top & Bot Walls", Assembly.GetExecutingAssembly().Location, "WpfControlLibrary202506.Commands.ChangeTopBotWalls");
        //    button_ChangeTopBotWalls.ToolTip = "Change Top & Bottom of Walls follow level Floors.";
        //    button_ChangeTopBotWalls.LongDescription = "Please select Walls in Model.";
        //    //Add icon for button
        //    button_ChangeTopBotWalls.LargeImage = bitimage_ChangeTopBotWalls;

        //    //Creating button
        //    PushButtonData button_ConvertToFamily = new PushButtonData("button_ConvertToFamily", "Model In-Place" + Environment.NewLine + " Convert To Family", Assembly.GetExecutingAssembly().Location, "WpfControlLibrary202506.Commands.ConvertToFamilyCommand");
        //    button_ConvertToFamily.ToolTip = "Convert Model In-Place To Family Revit.";
        //    button_ConvertToFamily.LongDescription = "Please select Model In-Place in Model.";
        //    //Add icon for button
        //    button_ConvertToFamily.LargeImage = bitimage_ConvertToFamily;

        //    //Creating button
        //    PushButtonData button_CopyToFamily = new PushButtonData("button_CopyToFamily", "Test Codes", Assembly.GetExecutingAssembly().Location, "WpfControlLibrary202506.Commands.TestCodes");
        //    button_CopyToFamily.ToolTip = "ToolTip: Test Codes.";
        //    button_CopyToFamily.LongDescription = "Description: Test Codes.";
        //    //Add icon for button
        //    button_CopyToFamily.LargeImage = bitimage_CopyToFamily;

        //    //Creating button
        //    PushButtonData button_RenameViews = new PushButtonData("button_RenameViews", "Rename Views", Assembly.GetExecutingAssembly().Location, "WpfControlLibrary202506.Commands.RenameViews");
        //    button_RenameViews.ToolTip = "ToolTip: Rename Views.";
        //    button_RenameViews.LongDescription = "Description: Rename Views.";
        //    //Add icon for button
        //    button_RenameViews.LargeImage = bitimage_RenameViews;

        //    //Creating button
        //    PushButtonData button_ModifyLocation = new PushButtonData("button_ModifyLocation", "Modify" + Environment.NewLine + " Location Point", Assembly.GetExecutingAssembly().Location, "WpfControlLibrary202506.Commands.ModifyLocationCommand");
        //    button_ModifyLocation.ToolTip = "ToolTip: Modify Location Point.";
        //    button_ModifyLocation.LongDescription = "Description: Modify Location Point.";
        //    //Add icon for button
        //    button_ModifyLocation.LargeImage = bitimage_ModifyLocation;

        //    //Add button to panel
        //    PushButton btn1 = panel_Drawing.AddItem(button1) as PushButton;
        //    //Creating line vertical between two button
        //    panel_Drawing.AddSeparator();

        //    //Add button to panel
        //    PushButton btn_RenameViews = panel_Drawing.AddItem(button_RenameViews) as PushButton;

        //    //panel_MatchGrids.AddSlideOut();

        //    //Add button to panel
        //    PushButton btn_Matchgrids = panel_LayoutDrawing.AddItem(button_MatchGrids) as PushButton;
        //    //Creating line vertical between two button
        //    //panel_LayoutDrawing.AddSeparator();

        //    //Add button to panel
        //    PushButton btn_ChangeTopBotWalls = panel_Modeling.AddItem(button_ChangeTopBotWalls) as PushButton;
        //    //Creating line vertical between two button
        //    panel_Modeling.AddSeparator();

        //    //Add button to panel
        //    PushButton btn_ConvertToFamily = panel_Modeling.AddItem(button_ConvertToFamily) as PushButton;
        //    panel_Modeling.AddSeparator();

        //    //Add button to panel
        //    PushButton btn_ModifyLocation = panel_Modeling.AddItem(button_ModifyLocation) as PushButton;
        //    panel_Modeling.AddSeparator();

        //    //Add button to panel
        //    PushButton btn_CopyToFamily = panel_Modeling.AddItem(button_CopyToFamily) as PushButton;
        //    panel_Modeling.AddSeparator();

        //    return Result.Succeeded;
        //}

        public Result OnStartup(UIControlledApplication application)
        {
            try
            {
                //TaskDialog.Show("TEST", "OnStartup called");
                //TaskDialog.Show("Resources",string.Join(Environment.NewLine,Assembly.GetExecutingAssembly().GetManifestResourceNames()));

                //Creating tab name is qmtran
                string nametab = "qmtran_ARC";
                string namepanel_Drawing = "ARC drawing";
                string namepanel_LayoutDrawing = "Layout Drawing";
                string namepanel_Model = "Modeling";

                try
                {
                    application.CreateRibbonTab(nametab);
                }
                catch { }

                //application.CreateRibbonTab(nametab);

                //Creating the bitimages
                //BitmapSource bt1image = BitmapFrame.Create(Assembly.GetExecutingAssembly().GetManifestResourceStream("WpfControlLibrary202506.Resources.MoveTextDimensions-32.png"));
                //BitmapSource bitimage_MatchGrids = BitmapFrame.Create(Assembly.GetExecutingAssembly().GetManifestResourceStream("WpfControlLibrary202506.Resources.MatchGrid_30.png"));
                //BitmapSource bitimage_ChangeTopBotWalls = BitmapFrame.Create(Assembly.GetExecutingAssembly().GetManifestResourceStream("WpfControlLibrary202506.Resources.ChangeTopBotWalls.png"));
                //BitmapSource bitimage_ConvertToFamily = BitmapFrame.Create(Assembly.GetExecutingAssembly().GetManifestResourceStream("WpfControlLibrary202506.Resources.ConvertToFamilyRevit.png"));
                //BitmapSource bitimage_CopyToFamily = BitmapFrame.Create(Assembly.GetExecutingAssembly().GetManifestResourceStream("WpfControlLibrary202506.Resources.TestCodes.png"));
                //BitmapSource bitimage_RenameViews = BitmapFrame.Create(Assembly.GetExecutingAssembly().GetManifestResourceStream("WpfControlLibrary202506.Resources.Rename.png"));
                //BitmapSource bitimage_ModifyLocation = BitmapFrame.Create(Assembly.GetExecutingAssembly().GetManifestResourceStream("WpfControlLibrary202506.Resources.ModifyLocation.png"));

                // Creating the bitimages (safe for Revit 2027)
                BitmapSource bt1image = LoadBitmap("WpfControlLibrary202506.Resources.MoveTextDimensions-32.png");
                BitmapSource bitimage_MatchGrids = LoadBitmap("WpfControlLibrary202506.Resources.MatchGrid_30.png");
                BitmapSource bitimage_ChangeTopBotWalls = LoadBitmap("WpfControlLibrary202506.Resources.ChangeTopBotWalls.png");
                BitmapSource bitimage_ConvertToFamily = LoadBitmap("WpfControlLibrary202506.Resources.ConvertToFamilyRevit.png");
                BitmapSource bitimage_CopyToFamily = LoadBitmap("WpfControlLibrary202506.Resources.TestCodes.png");
                BitmapSource bitimage_RenameViews = LoadBitmap("WpfControlLibrary202506.Resources.Rename.png");
                BitmapSource bitimage_ModifyLocation = LoadBitmap("WpfControlLibrary202506.Resources.ModifyLocation.png");

                //Creating panel name is "App Created by Quyet"
                RibbonPanel panel_Drawing = application.CreateRibbonPanel(nametab, namepanel_Drawing);
                RibbonPanel panel_LayoutDrawing = application.CreateRibbonPanel(nametab, namepanel_LayoutDrawing);
                RibbonPanel panel_Modeling = application.CreateRibbonPanel(nametab, namepanel_Model);

                //Creating button
                PushButtonData button1 = new PushButtonData("btnButton1", "Change" + Environment.NewLine + "Annotation", Assembly.GetExecutingAssembly().Location, "WpfControlLibrary202506.Commands.ModelessCommand");
                button1.ToolTip = "Automatically change type of Framing Tags follow Framily of Framing";
                button1.LongDescription = "Please select Framing Tags";
                //Add icon for button
                //button1.LargeImage = bt1image;
                if (bt1image != null)
                    button1.LargeImage = bt1image;

                //Creating button
                PushButtonData button_MatchGrids = new PushButtonData("button_MatchGrids", "Match Grids", Assembly.GetExecutingAssembly().Location, "WpfControlLibrary202506.Commands.MatchGrids");
                button_MatchGrids.ToolTip = "Match grids display from one view to all other view selected views.";
                button_MatchGrids.LongDescription = "Please select Views in Project Browser.";
                //Add icon for button

                if (bitimage_MatchGrids != null)
                    button_MatchGrids.LargeImage = bitimage_MatchGrids;

                //Creating button
                PushButtonData button_ChangeTopBotWalls = new PushButtonData("button_ChangeTopBotWalls", "Change" + Environment.NewLine + "Top & Bot Walls", Assembly.GetExecutingAssembly().Location, "WpfControlLibrary202506.Commands.ChangeTopBotWalls");
                button_ChangeTopBotWalls.ToolTip = "Change Top & Bottom of Walls follow level Floors.";
                button_ChangeTopBotWalls.LongDescription = "Please select Walls in Model.";
                //Add icon for button
                //button_ChangeTopBotWalls.LargeImage = bitimage_ChangeTopBotWalls;
                if (bitimage_ChangeTopBotWalls != null)
                    button_ChangeTopBotWalls.LargeImage = bitimage_ChangeTopBotWalls;

                //Creating button
                PushButtonData button_ConvertToFamily = new PushButtonData("button_ConvertToFamily", "Model In-Place" + Environment.NewLine + " Convert To Family", Assembly.GetExecutingAssembly().Location, "WpfControlLibrary202506.Commands.ConvertToFamilyCommand");
                button_ConvertToFamily.ToolTip = "Convert Model In-Place To Family Revit.";
                button_ConvertToFamily.LongDescription = "Please select Model In-Place in Model.";
                //Add icon for button
                //button_ConvertToFamily.LargeImage = bitimage_ConvertToFamily;
                if (bitimage_ConvertToFamily != null)
                    button_ConvertToFamily.LargeImage = bitimage_ConvertToFamily;

                //Creating button
                PushButtonData button_CopyToFamily = new PushButtonData("button_CopyToFamily", "Test Codes", Assembly.GetExecutingAssembly().Location, "WpfControlLibrary202506.Commands.TestCodes");
                button_CopyToFamily.ToolTip = "ToolTip: Test Codes.";
                button_CopyToFamily.LongDescription = "Description: Test Codes.";
                //Add icon for button
                //button_CopyToFamily.LargeImage = bitimage_CopyToFamily;
                if (bitimage_CopyToFamily != null)
                    button_CopyToFamily.LargeImage = bitimage_CopyToFamily;

                //Creating button
                PushButtonData button_RenameViews = new PushButtonData("button_RenameViews", "Rename Views", Assembly.GetExecutingAssembly().Location, "WpfControlLibrary202506.Commands.RenameViews");
                button_RenameViews.ToolTip = "ToolTip: Rename Views.";
                button_RenameViews.LongDescription = "Description: Rename Views.";
                //Add icon for button
                //button_RenameViews.LargeImage = bitimage_RenameViews;
                if (bitimage_RenameViews != null)
                    button_RenameViews.LargeImage = bitimage_RenameViews;

                //Creating button
                PushButtonData button_ModifyLocation = new PushButtonData("button_ModifyLocation", "Modify" + Environment.NewLine + " Location Point", Assembly.GetExecutingAssembly().Location, "WpfControlLibrary202506.Commands.ModifyLocationCommand");
                button_ModifyLocation.ToolTip = "ToolTip: Modify Location Point.";
                button_ModifyLocation.LongDescription = "Description: Modify Location Point.";
                //Add icon for button
                //button_ModifyLocation.LargeImage = bitimage_ModifyLocation;
                if (bitimage_ModifyLocation != null)
                    button_ModifyLocation.LargeImage = bitimage_ModifyLocation;

                //Add button to panel
                PushButton btn1 = panel_Drawing.AddItem(button1) as PushButton;
                //Creating line vertical between two button
                panel_Drawing.AddSeparator();

                //Add button to panel
                PushButton btn_RenameViews = panel_Drawing.AddItem(button_RenameViews) as PushButton;

                //panel_MatchGrids.AddSlideOut();

                //Add button to panel
                PushButton btn_Matchgrids = panel_LayoutDrawing.AddItem(button_MatchGrids) as PushButton;
                //Creating line vertical between two button
                //panel_LayoutDrawing.AddSeparator();

                //Add button to panel
                PushButton btn_ChangeTopBotWalls = panel_Modeling.AddItem(button_ChangeTopBotWalls) as PushButton;
                //Creating line vertical between two button
                panel_Modeling.AddSeparator();

                //Add button to panel
                PushButton btn_ConvertToFamily = panel_Modeling.AddItem(button_ConvertToFamily) as PushButton;
                panel_Modeling.AddSeparator();

                //Add button to panel
                PushButton btn_ModifyLocation = panel_Modeling.AddItem(button_ModifyLocation) as PushButton;
                panel_Modeling.AddSeparator();

                //Add button to panel
                PushButton btn_CopyToFamily = panel_Modeling.AddItem(button_CopyToFamily) as PushButton;
                panel_Modeling.AddSeparator();

                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                TaskDialog.Show("Startup Error", ex.ToString());
                return Result.Failed;
            }
        }

        public Result OnShutdown(UIControlledApplication application)
        {
            return Result.Succeeded;
        }

        private BitmapSource LoadBitmap(string resourceName)
        {
            Stream stream = Assembly.GetExecutingAssembly()
                                    .GetManifestResourceStream(resourceName);

            if (stream == null)
            {
                TaskDialog.Show("Resource Missing", $"Cannot find resource:\\n{resourceName}");
                return null;
            }

            BitmapFrame frame = BitmapFrame.Create(
                stream,
                BitmapCreateOptions.PreservePixelFormat,
                BitmapCacheOption.OnLoad);

            frame.Freeze();
            return frame;
        }
    }
}
