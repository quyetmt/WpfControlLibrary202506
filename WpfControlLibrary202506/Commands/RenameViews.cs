using Audit.Core;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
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
using System.Runtime.InteropServices;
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
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using MessageBox = System.Windows.Forms.MessageBox;
using Path = System.IO.Path;
using Transform = Autodesk.Revit.DB.Transform;
using View = Autodesk.Revit.DB.View;
namespace WpfControlLibrary202506.Commands
{
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    internal class RenameViews : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            UIDocument uidoc = commandData.Application.ActiveUIDocument;
            Autodesk.Revit.DB.Document doc = uidoc.Document;
            //Autodesk.Revit.DB.View activeView = uidoc.ActiveView;
            try
            {
                using (Transaction tran = new Transaction(doc, "Rename Views"))
                {
                    tran.Start();
                    // Get the selected element IDs
                    ICollection<ElementId> selectedIds = uidoc.Selection.GetElementIds();

                    if (selectedIds.Count == 0)
                    {
                        TaskDialog.Show("Rename Views", "Please select one or more views in Project Browser.");
                        return Result.Cancelled;
                    }

                    List<ViewInfos> viewInfos = new List<ViewInfos>();
                    foreach (ElementId id in selectedIds)
                    {
                        View view = doc.GetElement(id) as View;
                        if (view == null || view.IsTemplate) continue;
                        viewInfos.Add(new ViewInfos
                        {
                            ViewName = view.Name,
                            ViewId = view.Id
                        });
                    }

                    // Show the rename view form
                    RenameViewForm renameViewForm = new RenameViewForm(viewInfos);
                    bool? result = renameViewForm.ShowDialog();
                    if (result != true)
                    {
                        return Result.Cancelled;
                    }

                    string searchText = renameViewForm.FindText;
                    string replaceText = renameViewForm.ReplaceText.Trim();
                    string endText = renameViewForm.EndText.Trim();

                    foreach (ElementId id in selectedIds)
                    {
                        Element e = doc.GetElement(id);

                        if (e is View view)
                        {
                            if (!view.Name.Contains(searchText)) continue;

                            //string newName = view.Name.Replace(searchText, replaceText) + endText;

                            try
                            {
                                //view.Name = newName;

                                if (!string.IsNullOrEmpty(searchText))
                                {
                                    view.Name = view.Name.Replace(searchText, replaceText) + endText;
                                }
                                else
                                {
                                    view.Name = view.Name + endText;
                                }
                            }
                            catch
                            {
                                // Duplicate name or invalid name
                            }
                            //viewInfos.Add(new ViewInfos
                            //{
                            //    NewViewName = view.Name
                            //});
                        }
                    }
                    TaskDialog.Show("Selected View", "Finished renaming views.");

                    tran.Commit();
                }

                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error: {ex.Message}");
                return Result.Failed;
            }
        }
    }
}
