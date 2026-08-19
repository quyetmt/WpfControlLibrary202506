using System;
using System.IO;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Events;

namespace WpfControlLibrary202506.Commands
{
    public static class FormworkIdleRunner
    {
        public static readonly string CommandDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            @"Downloads\Revit MCP on Grok\revit_exec");

        public static readonly string CommandFile = Path.Combine(CommandDir, "command.txt");
        public static readonly string ResultFile = Path.Combine(CommandDir, "result.txt");

        private static ExternalEvent _event;
        private static FormworkIdleHandler _handler;
        private static bool _busy;
        private static DateTime _lastCheck = DateTime.MinValue;

        public static void Register(UIControlledApplication application)
        {
            try
            {
                Directory.CreateDirectory(CommandDir);
                application.Idling += OnIdling;
            }
            catch
            {
            }
        }

        private static void OnIdling(object sender, IdlingEventArgs e)
        {
            if (_busy)
                return;
            if ((DateTime.Now - _lastCheck).TotalMilliseconds < 800)
                return;
            _lastCheck = DateTime.Now;

            try
            {
                if (!File.Exists(CommandFile))
                    return;
                string cmd = File.ReadAllText(CommandFile).Trim();
                File.Delete(CommandFile);
                if (string.IsNullOrEmpty(cmd))
                    return;

                if (_handler == null)
                {
                    _handler = new FormworkIdleHandler();
                    _event = ExternalEvent.Create(_handler);
                }
                _handler.Command = cmd;
                _busy = true;
                _event.Raise();
            }
            catch (Exception ex)
            {
                try { File.WriteAllText(ResultFile, "IDLE ERROR: " + ex.Message); } catch { }
            }
        }

        public static void ClearBusy()
        {
            _busy = false;
        }
    }

    public class FormworkIdleHandler : IExternalEventHandler
    {
        public string Command { get; set; }

        public void Execute(UIApplication app)
        {
            try
            {
                UIDocument uidoc = app.ActiveUIDocument;
                if (uidoc == null)
                {
                    File.WriteAllText(FormworkIdleRunner.ResultFile, "No active document.");
                    return;
                }
                string cmd = Command ?? string.Empty;
                string result;
                if (cmd.StartsWith("formwork", StringComparison.OrdinalIgnoreCase))
                {
                    double mm = 20.0;
                    string[] parts = cmd.Split(new char[] { ' ', '\t', ':' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length > 1)
                    {
                        string num = parts[1].Replace("mm", string.Empty);
                        double parsed;
                        if (double.TryParse(num, out parsed))
                            mm = parsed;
                    }
                    result = FormworkBuilder.Run(uidoc.Document, uidoc.ActiveView, mm);
                }
                else
                {
                    result = "Unknown command: " + cmd;
                }
                File.WriteAllText(FormworkIdleRunner.ResultFile, result);
            }
            catch (Exception ex)
            {
                try { File.WriteAllText(FormworkIdleRunner.ResultFile, "ERROR: " + ex.ToString()); } catch { }
            }
            finally
            {
                FormworkIdleRunner.ClearBusy();
            }
        }

        public string GetName()
        {
            return "FormworkIdleHandler";
        }
    }
}
