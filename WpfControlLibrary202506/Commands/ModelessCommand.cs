using System;
using System.IO;
using System.Windows;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Autodesk.Revit.UI;
using Autodesk.Revit.DB;
using WpfControlLibrary202506.Windows;

namespace WpfControlLibrary202506.Commands
{
    public class ModelessCommand : IExternalCommand
    {
        public static ExternalEvent externalEvent;
        public static RequestHandler handler;
        public static WPF_ChangeAnnotation wpf_ChangeAnnotation;
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            if (wpf_ChangeAnnotation != null && wpf_ChangeAnnotation.IsVisible)
            {
                wpf_ChangeAnnotation.Focus();
                return Result.Succeeded;
            }

            handler = new RequestHandler();
            externalEvent = ExternalEvent.Create(handler);
            wpf_ChangeAnnotation = new WPF_ChangeAnnotation(externalEvent, handler, commandData);
            wpf_ChangeAnnotation.Show();

            return Result.Succeeded;
        }
    }

    public class RequestHandler : IExternalEventHandler
    {
        public Request Request { get; set; } = new Request();
        public ExternalCommandData CommandData { get; set; }

        public void Execute(UIApplication app)
        {
            UIDocument uidoc = app.ActiveUIDocument;
            Document doc = uidoc.Document;

            switch (Request.Take())
            {
                case RequestId.SelectElement:
                    TaskDialog.Show("Modeless", "Revit is ready to select elements.");
                    break;
            }
        }

        public string GetName() => "Modeless WPF RequestHandler";
    }

    public enum RequestId
    {
        None,
        SelectElement
    }

    public class Request
    {
        private volatile RequestId _request = RequestId.None;

        public void Make(RequestId request) => _request = request;
        public RequestId Take()
        {
            RequestId result = _request;
            _request = RequestId.None;
            return result;
        }
    }
}
