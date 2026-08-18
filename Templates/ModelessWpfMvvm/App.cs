using System.Linq;
using System.Reflection;
using Autodesk.Revit.UI;

namespace RevitModelessWpfMvvmTemplate
{
    public sealed class App : IExternalApplication
    {
        // TODO: ADDIN NAME
        private const string AddinName = "Modeless WPF MVVM";

        // TODO: RIBBON NAME
        private const string RibbonTabName = "QMT Tools";
        private const string RibbonPanelName = "Modeless Tools";

        public Result OnStartup(UIControlledApplication application)
        {
            try
            {
                application.CreateRibbonTab(RibbonTabName);
            }
            catch (Autodesk.Revit.Exceptions.ArgumentException)
            {
                // The tab already exists. Reuse it so multiple add-ins can share a tab.
            }

            RibbonPanel panel = application
                .GetRibbonPanels(RibbonTabName)
                .FirstOrDefault(item => item.Name == RibbonPanelName);

            if (panel == null)
            {
                panel = application.CreateRibbonPanel(RibbonTabName, RibbonPanelName);
            }

            PushButtonData buttonData = new PushButtonData(
                "ShowModelessWindow",
                "Open" + System.Environment.NewLine + AddinName,
                Assembly.GetExecutingAssembly().Location,
                typeof(ShowWindowCommand).FullName);

            buttonData.ToolTip = "Open the modeless WPF + MVVM window.";
            panel.AddItem(buttonData);

            return Result.Succeeded;
        }

        public Result OnShutdown(UIControlledApplication application)
        {
            WindowManager.Shutdown();
            return Result.Succeeded;
        }
    }
}
