using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;

sealed class AppPicker:Form {
    public string Selected;
    public AppPicker(Catalog apps){
        Style.Window(this,"Uygulama seç",370,380);
        Style.At(this,Style.Label("Uygulama ara",300,28,12,true),18,14);
        var query=new TextBox();query.SetBounds(18,49,334,28);Controls.Add(query);
        var results=new ListBox();results.SetBounds(18,88,334,218);Controls.Add(results);
        Action filter=()=>{
            results.Items.Clear();
            foreach(var item in apps.Items.Where(x=>x.Key.Contains(Catalog.Key(query.Text))).OrderBy(x=>x.Key))
                results.Items.Add(new Item{PathName=item.Value});
            if(results.Items.Count>0)results.SelectedIndex=0;
        };
        Action choose=()=>{var i=results.SelectedItem as Item;if(i!=null){Selected=i.PathName;DialogResult=DialogResult.OK;}};
        query.TextChanged+=(s,e)=>filter();results.DoubleClick+=(s,e)=>choose();
        var select=Style.Btn("Ekle",84,33,true);Style.At(this,select,268,324);select.Click+=(s,e)=>choose();AcceptButton=select;
        var browse=Style.Btn("Dosya seç…",110,33);Style.At(this,browse,18,324);
        browse.Click+=(s,e)=>{using(var d=new OpenFileDialog{DereferenceLinks=false})if(d.ShowDialog(this)==DialogResult.OK){Selected=d.FileName;DialogResult=DialogResult.OK;}};
        filter();
    }
    sealed class Item {public string PathName;public override string ToString(){return Path.GetFileNameWithoutExtension(PathName);}}
}
