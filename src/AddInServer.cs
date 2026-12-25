using System.Runtime.InteropServices;
using Inventor;
using Forms=System.Windows.Forms;
using Drawing=System.Drawing;

namespace InventorSvgImport;

[ComVisible(true)]
[Guid("E8362DCA-4C5F-4BCC-9D50-A22C4D211FE9")]
[ClassInterface(ClassInterfaceType.None)]
public sealed class AddInServer:ApplicationAddInServer
{
    private const string ClientId="{E8362DCA-4C5F-4BCC-9D50-A22C4D211FE9}";
    private Inventor.Application? app;
    private ButtonDefinition? button;
    public void Activate(ApplicationAddInSite addInSiteObject,bool firstTime)
    {
        app=addInSiteObject.Application;
        button=app.CommandManager.ControlDefinitions.AddButtonDefinition("Import SVG",
            "InventorSvgImport.Import",CommandTypesEnum.kShapeEditCmdType,ClientId,
            "Import SVG curves into a 2D sketch","Import SVG");
        button.OnExecute+=OnExecute;
        if(firstTime)
        {
            var tab=app.UserInterfaceManager.Ribbons["Part"].RibbonTabs["id_TabSketch"];
            var panel=tab.RibbonPanels.Add("SVG","InventorSvgImport.Panel",ClientId);
            panel.CommandControls.AddButton(button,false,true);
        }
    }
    public void Deactivate()
    {
        if(button!=null)button.OnExecute-=OnExecute;
        button=null;app=null;
    }
    public object Automation=>null!;
    public void ExecuteCommand(int commandID){}
    private void OnExecute(NameValueMap context)
    {
        if(app==null)return;
        var owner=new Owner(new IntPtr(app.MainFrameHWND));
        try
        {
            if(app.ActiveDocument is not PartDocument || app.ActiveEditObject is not PlanarSketch sketch)
            {
                Forms.MessageBox.Show(owner,"Open a part and edit a 2D sketch first.","Import SVG");return;
            }
            using var file=new Forms.OpenFileDialog{Filter="SVG files (*.svg)|*.svg",Title="Import SVG",CheckFileExists=true};
            if(file.ShowDialog(owner)!=Forms.DialogResult.OK)return;
            SvgDrawing drawing=SvgReader.Read(file.FileName);
            using var dialog=new ScaleDialog(drawing);
            if(dialog.ShowDialog(owner)!=Forms.DialogResult.OK)return;
            int count=new SketchWriter(app,sketch).Write(drawing,dialog.ScaleFactor);
            app.ActiveView.Update();
            Forms.MessageBox.Show(owner,$"Imported {count} curves.\nClosed source contours: {drawing.Contours.Count(c=>c.Closed)}.",
                "Import SVG",Forms.MessageBoxButtons.OK,Forms.MessageBoxIcon.Information);
        }
        catch(Exception ex)
        {
            Forms.MessageBox.Show(owner,ex.ToString(),"SVG import failed",Forms.MessageBoxButtons.OK,Forms.MessageBoxIcon.Error);
        }
    }
    private sealed class Owner(IntPtr handle):Forms.IWin32Window{public IntPtr Handle=>handle;}
}

internal sealed class ScaleDialog:Forms.Form
{
    private readonly Forms.NumericUpDown scale=new(){DecimalPlaces=2,Minimum=0.01m,Maximum=100000m,Value=100,Increment=1,Width=130};
    public double ScaleFactor=>(double)scale.Value/100.0;
    public ScaleDialog(SvgDrawing drawing)
    {
        Text="Import SVG — scale";AutoScaleMode=Forms.AutoScaleMode.Dpi;FormBorderStyle=Forms.FormBorderStyle.FixedDialog;
        StartPosition=Forms.FormStartPosition.CenterParent;MinimizeBox=false;MaximizeBox=false;ShowInTaskbar=false;
        AutoSize=true;AutoSizeMode=Forms.AutoSizeMode.GrowAndShrink;Padding=new Forms.Padding(16);
        var layout=new Forms.TableLayoutPanel{AutoSize=true,ColumnCount=2,Padding=new Forms.Padding(0),Dock=Forms.DockStyle.Fill};
        Forms.Label Label(string text)=>new(){Text=text,AutoSize=true,Anchor=Forms.AnchorStyles.Left,Margin=new Forms.Padding(3,8,3,8)};
        void Row(Forms.Control left,Forms.Control right){int row=layout.RowCount++;layout.Controls.Add(left,0,row);layout.Controls.Add(right,1,row);}
        Row(Label("Source viewport:"),Label($"{drawing.WidthMm:0.###} × {drawing.HeightMm:0.###} mm"));
        Row(Label("Scale (%):"),scale);
        var dimensions=Label("");Row(Label("Imported viewport:"),dimensions);
        void UpdateDimensions()=>dimensions.Text=$"{drawing.WidthMm*ScaleFactor:0.###} × {drawing.HeightMm*ScaleFactor:0.###} mm";
        scale.ValueChanged+=(_,_)=>UpdateDimensions();UpdateDimensions();
        Row(Label("Geometry:"),Label($"{drawing.Contours.Sum(c=>c.Curves.Count)} curves"));
        if(drawing.Warnings.Count>0)
        {
            var warning=Label(string.Join("\n",drawing.Warnings.Distinct().Take(8)));
            warning.MaximumSize=new Drawing.Size(420,0);
            layout.Controls.Add(warning,0,layout.RowCount++);layout.SetColumnSpan(warning,2);
        }
        var buttons=new Forms.FlowLayoutPanel{AutoSize=true,FlowDirection=Forms.FlowDirection.RightToLeft,Dock=Forms.DockStyle.Fill};
        var ok=new Forms.Button{Text="Import",DialogResult=Forms.DialogResult.OK,AutoSize=true};
        var cancel=new Forms.Button{Text="Cancel",DialogResult=Forms.DialogResult.Cancel,AutoSize=true};
        buttons.Controls.Add(ok);buttons.Controls.Add(cancel);
        layout.Controls.Add(buttons,0,layout.RowCount++);layout.SetColumnSpan(buttons,2);
        AcceptButton=ok;CancelButton=cancel;Controls.Add(layout);
    }
}
