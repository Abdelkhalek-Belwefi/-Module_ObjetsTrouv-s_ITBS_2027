using ObjetsTrouves.Models;
using ObjetsTrouves.Services;
namespace ObjetsTrouves.Forms;
public partial class DashboardForm : Form
{
    private AppService? service;
    private TypeAnnonce? filter;
    private List<Annonce> all = new();
    private bool arranging;
    public DashboardForm() { InitializeComponent(); }
    public DashboardForm(AppService app) : this()
    {
        service = app;
        bool admin = app.Session?.Role == Role.Administrateur;
        sessionLabel.Text = app.Session?.Nom + "\n" + (admin ? "Administrateur" : "Espace Étudiant");
        btnAdmin.Visible = admin; btnDeclare.Visible = btnSideDeclare.Visible = btnDemo.Visible = !admin;
        btnMine.Enabled = btnClaims.Enabled = false;
        btnMine.Text = "▤   Mes annonces (S2)"; btnClaims.Text = "♧   Réclamations (S2)";
        btnHome.Click += (_,_) => { filter=null; Reload(); };
        btnObjects.Click += (_,_) => { filter=null; Reload(); };
        btnDeclare.Click += (_,_) => Choose(); btnSideDeclare.Click += (_,_) => Choose();
        btnLogout.Click += (_,_) => Close();
        btnAdmin.Click += (_,_) => { try { using var f=new SettingsForm(app); f.ShowDialog(this); Reload(); } catch(Exception e){Ui.Error(e);} };
        btnAll.Click += (_,_) => SetFilter(null); btnFound.Click += (_,_) => SetFilter(TypeAnnonce.Trouve); btnLost.Click += (_,_) => SetFilter(TypeAnnonce.Perdu);
        btnDemo.Click += (_,_) => LoadExamples();
        foreach (var p in new Control[]{logo, btnObjects, btnDeclare, tip, btnLogout, hero, heroIcon, statActive, statFound, statLost, iconActive, iconFound, iconLost, btnAll, btnFound, btnLost, btnDemo, empty}) Ui.Round(p,12);
        Resize += (_,_) => Arrange(); Shown += (_,_) => Arrange();
        Reload();
    }
    private void Choose()
    {
        if(service?.Session?.Role!=Role.Etudiant)return;
        using var choice=new ChoiceForm();
        if(choice.ShowDialog(this)==DialogResult.OK)Declare(choice.SelectedType);
    }
    private void Declare(TypeAnnonce type)
    {
        if(service==null)return;
        try { using var f=new DeclarationForm(service,type); if(f.ShowDialog(this)==DialogResult.OK){filter=type;Reload();var a=all.FirstOrDefault(x=>x.Id==f.PublishedId);if(a!=null)Details(a);} }
        catch(Exception e){Ui.Error(e);}
    }
    private void Details(Annonce a) { if(service==null)return; using var f=new DetailsForm(service,a);f.ShowDialog(this); }
    private void SetFilter(TypeAnnonce? type){filter=type;RenderCards();}
    private void Reload()
    {
        if(service==null)return;
        try {
            all=service.List(TypeAnnonce.Trouve).Concat(service.List(TypeAnnonce.Perdu)).OrderByDescending(x=>x.CreeLe).ToList();
            numActive.Text=all.Count(x=>x.Statut=="OPEN").ToString();
            numFound.Text=all.Count(x=>x.Type==TypeAnnonce.Trouve).ToString();
            numLost.Text=all.Count(x=>x.Type==TypeAnnonce.Perdu).ToString();
            RenderCards();
        } catch(Exception e){Ui.Error(e);}
    }
    private void RenderCards()
    {
        if(service==null)return;
        var list=all.Where(a=>filter==null||a.Type==filter).ToList();
        cards.SuspendLayout();
        try{
            foreach(Control child in cards.Controls.Cast<Control>().ToArray())child.Dispose();
            foreach(var a in list){var card=new AnnonceCard();card.Bind(service,a,()=>Details(a));cards.Controls.Add(card);}
            empty.Visible=list.Count==0; cards.Visible=list.Count>0;
            count.Text=$"{list.Count} annonce{(list.Count>1?"s":"")} · données locales";
            btnAll.Text="Tous";btnFound.Text=$"Trouvé {all.Count(a=>a.Type==TypeAnnonce.Trouve)}";btnLost.Text=$"Perdu {all.Count(a=>a.Type==TypeAnnonce.Perdu)}";
            Mark(btnAll,filter==null);Mark(btnFound,filter==TypeAnnonce.Trouve);Mark(btnLost,filter==TypeAnnonce.Perdu);
        }finally{cards.ResumeLayout();}
        Arrange();
    }
    private static void Mark(Button b,bool active){b.BackColor=active?Color.FromArgb(238,234,250):Color.White;b.ForeColor=active?Color.FromArgb(91,70,190):Color.FromArgb(103,108,125);}
    private void Arrange()
    {
        if(arranging||IsDisposed)return;arranging=true;
        try{
            int side=232, head=82;
            sidebar.SetBounds(0,0,side,ClientSize.Height);
            header.SetBounds(side,0,Math.Max(1,ClientSize.Width-side),head);
            scroll.SetBounds(side,head,Math.Max(1,ClientSize.Width-side),Math.Max(1,ClientSize.Height-head));
            sessionLabel.Top=Math.Max(425,sidebar.Height-110);btnLogout.Top=Math.Max(480,sidebar.Height-53);
            tip.Visible=sidebar.Height>=700;
            btnDeclare.Left=Math.Max(400,header.Width-230);
            int w=Math.Max(570,scroll.ClientSize.Width-76);
            int offset=scroll.AutoScrollPosition.Y;
            content.SetBounds(30,24+offset,w,content.Height);
            hero.Width=w;heroTitle.Width=Math.Max(300,w-200);heroText.Width=Math.Max(280,w-205);heroIcon.Left=w-120;
            int sw=(w-28)/3;
            var stats=new[]{statActive,statFound,statLost};
            var nums=new[]{numActive,numFound,numLost};var labels=new[]{labelActive,labelFound,labelLost};
            for(int i=0;i<3;i++){stats[i].SetBounds(i*(sw+14),190,sw,74);nums[i].Width=labels[i].Width=Math.Max(70,sw-76);}
            btnAll.Left=w-282;btnLost.Left=w-186;btnFound.Left=w-90;
            explore.Width=Math.Max(240,w-290);exploreSub.Width=Math.Max(240,w-290);
            scopeHint.Width=w-250;btnDemo.Left=w-238; count.Width=w;
            cards.Width=w;empty.Width=w;
            int columns=w>=910?3:w>=590?2:1;
            int cw=(w-14*columns)/columns;
            foreach(Control card in cards.Controls)card.Width=cw;
            int rows=(cards.Controls.Count+columns-1)/columns;
            cards.Height=Math.Max(145,rows*386+4);content.Height=447+Math.Max(145,rows*386+4)+18;
            scroll.AutoScrollMinSize=new Size(0,content.Height+48);
        }finally{arranging=false;}
    }
    private void LoadExamples()
    {
        if(service==null)return;
        if(MessageBox.Show("Ajouter trois annonces fictives à votre base locale ? Ces exemples ne proviennent pas d’ITBS.","Démonstration",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
        try { service.AddDemoExamples(Path.Combine(AppContext.BaseDirectory,"Assets")); Reload(); }
        catch(Exception e){Ui.Error(e);Reload();}
    }
}
