using System.IO;
using System.Reflection;
using Autodesk.Revit.DB.Events;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Events;

namespace QmtranBridge
{
    public sealed class App : IExternalApplication
    {
        const string TabName = "qmtran_ARC";
        static readonly string QmtDll = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            @"Autodesk\Revit\Addins\2027\WpfControlLibrary202506\WpfControlLibrary202506.dll");
        const string QmtType = "WpfControlLibrary202506.Applications.qmt";

        static readonly string LogPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            @"Autodesk\Revit\Addins\2027\WpfControlLibrary202506\qmtran-bridge.log");

        UIControlledApplication? _ui;
        bool _started;

        public Result OnStartup(UIControlledApplication application)
        {
            _ui = application;
            Log("OnStartup");
            application.ControlledApplication.ApplicationInitialized += OnAppInitialized;
            application.Idling += OnIdling;
            return Result.Succeeded;
        }

        public Result OnShutdown(UIControlledApplication application)
        {
            application.ControlledApplication.ApplicationInitialized -= OnAppInitialized;
            application.Idling -= OnIdling;
            return Result.Succeeded;
        }

        void OnAppInitialized(object? sender, ApplicationInitializedEventArgs e)
        {
            Log("ApplicationInitialized");
            StartQmt("ApplicationInitialized");
        }

        void OnIdling(object? sender, IdlingEventArgs e)
        {
            StartQmt("Idling");
        }

        void StartQmt(string reason)
        {
            if (_started || _ui is null)
                return;

            if (TabExists(_ui, TabName))
            {
                _started = true;
                Detach();
                Log("tab already exists, skip (" + reason + ")");
                return;
            }

            _started = true;
            Detach();

            try
            {
                if (!File.Exists(QmtDll))
                    throw new FileNotFoundException("qmtran DLL missing", QmtDll);

                var asm = Assembly.LoadFrom(QmtDll);
                var type = asm.GetType(QmtType, throwOnError: true)!;
                var inst = Activator.CreateInstance(type)
                    ?? throw new InvalidOperationException("Cannot create " + QmtType);
                var method = type.GetMethod(
                    "OnStartup",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    ?? throw new MissingMethodException(QmtType, "OnStartup");
                var result = method.Invoke(inst, new object[] { _ui });
                Log("qmt.OnStartup via " + reason + ", result=" + result);
            }
            catch (Exception ex)
            {
                _started = false;
                Log(ex.ToString());
            }
        }

        void Detach()
        {
            if (_ui is null)
                return;
            _ui.ControlledApplication.ApplicationInitialized -= OnAppInitialized;
            _ui.Idling -= OnIdling;
        }

        static bool TabExists(UIControlledApplication ui, string name)
        {
            try
            {
                ui.GetRibbonPanels(name);
                return true;
            }
            catch
            {
                return false;
            }
        }

        static void Log(string message)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);
                File.AppendAllText(LogPath, DateTime.Now.ToString("s") + " " + message + Environment.NewLine);
            }
            catch
            {
            }
        }
    }
}
