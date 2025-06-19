//using Autodesk.Revit.UI.Selection;
//using Autodesk.Revit.UI;
//using System;
//using System.Collections.Generic;
//using System.Linq;
//using System.Text;
//using System.Threading.Tasks;
//using Autodesk.Revit.DB;
//using Autodesk.Revit.UI;

//namespace WpfControlLibrary202506.Commands
//{
   
//    public class RequestHandler : IExternalEventHandler
//    {
//        public Request Request { get; set; } = new Request();
//        public ExternalCommandData CommandData { get; set; }

//        public void Execute(UIApplication app)
//        {
//            UIDocument uidoc = app.ActiveUIDocument;
//            Document doc = uidoc.Document;

//            switch (Request.Take())
//            {
//                case RequestId.SelectElement:
//                    //Get Element by PickObject
//                    Reference r = uidoc.Selection.PickObject(ObjectType.Element);

//                    using (Transaction tran = new Transaction(doc, "Delete Element Id: " + r.ElementId))
//                    {
//                        tran.Start();
//                        if (r != null)
//                        {
//                            //TaskDialog.Show("Element Id: ", r.ElementId.ToString());
//                            //doc.Delete(r.ElementId);

//                            TaskDialog taskDialog = new TaskDialog("Delete Element Selected");
//                            taskDialog.MainContent = "Do you want to delete this object";
//                            taskDialog.CommonButtons = TaskDialogCommonButtons.Ok | TaskDialogCommonButtons.Cancel;

//                            if (taskDialog.Show() == TaskDialogResult.Ok)
//                            {
//                                doc.Delete(r.ElementId);
//                                TaskDialog.Show("Delete Element Selected", "You deleted this object, Id: " + r.ElementId.ToString());
//                                tran.Commit();
//                            }
//                            else
//                            {
//                                TaskDialog.Show("Delete Element Selected", "This object, Id: " + r.ElementId.ToString() + " have not deleted");
//                                tran.RollBack();
//                            }
//                        }
//                        //tran.Commit();
//                    }


//                    TaskDialog.Show("Modeless", "Revit is ready to select elements.");
//                    break;
//            }
//        }

       
//        public string GetName() => "Modeless WPF RequestHandler";
//    }
//    public class ABC
//    {
//        public void GetABC()
//        {

//        }
//    }
