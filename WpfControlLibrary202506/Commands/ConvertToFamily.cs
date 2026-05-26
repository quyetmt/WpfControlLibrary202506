using Audit.Core;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using Azure;
using Microsoft.Azure.Cosmos.Linq;
using Microsoft.Azure.Documents;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Reflection.Emit;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Forms;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Shapes;
using System.Xml;
using System.Xml.Linq;
using WpfControlLibrary202506.Filters;
using WpfControlLibrary202506.Windows;

namespace WpfControlLibrary202506.Commands
{
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    internal class ConvertToFamily : IExternalCommand
    {
        public static ExternalEvent externalEvent; //Not change
        public static RequestHandler_ConvertToFamily handler_ConvertToFamily;
        public static ConvertToFamily convertToFamily;
        private bool IsVisible;

        // Add this constructor
        public ConvertToFamily(ExternalEvent externalEvent, RequestHandler_ConvertToFamily handler, ExternalCommandData commandData)
        {
            // Initialize as needed, e.g.:
            ConvertToFamily.externalEvent = externalEvent;
            ConvertToFamily.handler_ConvertToFamily = handler;
            // Optionally store commandData if needed
        }

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            UIDocument uidoc = commandData.Application.ActiveUIDocument;
            Autodesk.Revit.DB.Document doc = uidoc.Document;
            //Autodesk.Revit.DB.View activeView = uidoc.ActiveView;

            if (convertToFamily != null && convertToFamily.IsVisible)
            {
                convertToFamily.Focus();
                return Result.Succeeded;
            }
            handler_ConvertToFamily = new RequestHandler_ConvertToFamily();
            externalEvent = ExternalEvent.Create(handler_ConvertToFamily);
            convertToFamily = new ConvertToFamily(externalEvent, handler_ConvertToFamily, commandData);
            convertToFamily.Show();

            return Result.Succeeded;
        }

        private void Focus()
        {
            throw new NotImplementedException();
        }

        // Add this method to fix CS1061
        public void Show()
        {
            // Implement the logic to display the UI or window as needed.
            // If this class is meant to show a WPF Window, you should inherit from Window.
            // For now, just set IsVisible to true as a placeholder.
            IsVisible = true;
        }
    }

    public class RequestHandler_ConvertToFamily : IExternalEventHandler
    {
        public Request_ConvertToFamily Request_ConvertToFamily { get; set; } = new Request_ConvertToFamily();
        public ExternalCommandData CommandData { get; set; } //Not change
        public Element element { get; set; }

        public void Execute(UIApplication app)
        {
            UIDocument uidoc = app.ActiveUIDocument;
            Autodesk.Revit.DB.Document doc = uidoc.Document;

            switch (Request_ConvertToFamily.Take())
            {
                //Use to Cloud framing tags error
                case RequestId_ConvertToFamily.ConvertToFamily:

                    using (Transaction tran = new Transaction(doc, "Select Walls"))
                    {
                        tran.Start();

                        //Get Element by PickObject follow Category
                        Reference pickElement = (Reference)uidoc.Selection.PickObjects(ObjectType.Element, "Pick Model In-Place");
                        Element ele_ModelInPlace = doc.GetElement(pickElement);

                        tran.Commit();
                    }
                    break;

            }
        }

        public string GetName() => "Modeless WPF RequestHandler";
    }

    public enum RequestId_ConvertToFamily
    {
        None,
        ConvertToFamily
    }

    public class Request_ConvertToFamily
    {
        private volatile RequestId_ConvertToFamily _request = RequestId_ConvertToFamily.None;

        public void Make(RequestId_ConvertToFamily request) => _request = request;
        public RequestId_ConvertToFamily Take()
        {
            RequestId_ConvertToFamily result = _request;
            _request = RequestId_ConvertToFamily.None;
            return result;
        }
    }

}
