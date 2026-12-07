using System.Security.Cryptography;
using System.Text.Json;
using ObjetsTrouves.Models;
namespace ObjetsTrouves.Services;
public sealed class AppService
{
    public const string PointCollecte = "Point de collecte";
    public const string Garde = "Je le garde";
    private readonly string root, database;
    private readonly JsonSerializerOptions json = new() { WriteIndented = true };
    private Donnees data;
    public PhotoService Photos { get; }
    public Utilisateur? Session { get; private set; }
    public string Root => root;
    public AppService(string? location = null)
    {
        root = location ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ITBS", "ObjetsTrouves");
        Directory.CreateDirectory(root);
        database = Path.Combine(root, "database.json");
        Photos = new PhotoService(Path.Combine(root, "photos"));
        if (File.Exists(database)) data = JsonSerializer.Deserialize<Donnees>(File.ReadAllText(database), json) ?? throw new IOException("Base de données illisible.");
        else { data = Seed(); Save(data); }
    }
    private T Copy<T>(T value) => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value, json), json)!;
    private void Write<T>(string path, T value)
    {
        string temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(value,json));
        File.Move(temp,path,true);
    }
    private void Save(Donnees next) { Write(database,next); data = next; }
    public static string Hash(string value)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(value, salt, 150000, HashAlgorithmName.SHA256, 32);
        return Convert.ToBase64String(salt) + ":" + Convert.ToBase64String(hash);
    }
    public static bool Check(string value, string encoded)
    {
        try { var p = encoded.Split(':'); return CryptographicOperations.FixedTimeEquals(Convert.FromBase64String(p[1]), Rfc2898DeriveBytes.Pbkdf2(value,Convert.FromBase64String(p[0]),150000,HashAlgorithmName.SHA256,32)); }
        catch { return false; }
    }
    public bool Login(string login, string password)
    {
        Session = null;
        var u = data.Utilisateurs.FirstOrDefault(x => x.Login.Equals(login.Trim(), StringComparison.OrdinalIgnoreCase));
        if (u == null || !Check(password,u.MotDePasseHash)) return false;
        Session = Copy(u); Session.MotDePasseHash = ""; return true;
    }
    public void Logout() => Session = null;
    private Utilisateur Require(Role role) => Session?.Role == role ? Session : throw new InvalidOperationException("Accès non autorisé.");
    public List<Categorie> Categories(bool all = false) { if(all) Require(Role.Administrateur); return Copy(data.Categories.Where(x=>all || x.Active).ToList()); }
    public List<Zone> Zones(bool all = false) { if(all) Require(Role.Administrateur); return Copy(data.Zones.Where(x=>all || x.Active).ToList()); }
    public string CategoryName(Guid id) => data.Categories.FirstOrDefault(x=>x.Id==id)?.NomFr ?? "Inconnue";
    public string ZoneName(Guid? id) => data.Zones.FirstOrDefault(x=>x.Id==id)?.Nom ?? "Inconnue";
    public static string[] Items(string s) => s.Split(new[]{';','\n','\r'},StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    public void SaveCategory(Categorie c)
    {
        Require(Role.Administrateur); c = Copy(c); c.NomFr=c.NomFr.Trim(); c.NomAr=c.NomAr.Trim(); c.NomEn=c.NomEn.Trim();
        if (c.NomFr.Length==0 || c.NomAr.Length==0 || c.NomEn.Length==0) throw new InvalidOperationException("Les trois noms sont obligatoires.");
        if(c.ConservationJours<1 || c.ConservationJours>3650) throw new InvalidOperationException("Durée : 1 à 3650 jours.");
        if(data.Categories.Any(x=>x.Id!=c.Id && (x.NomFr.Equals(c.NomFr,StringComparison.OrdinalIgnoreCase)||x.NomAr.Equals(c.NomAr,StringComparison.OrdinalIgnoreCase)||x.NomEn.Equals(c.NomEn,StringComparison.OrdinalIgnoreCase)))) throw new InvalidOperationException("Cette catégorie existe déjà.");
        var next=Copy(data); var i=next.Categories.FindIndex(x=>x.Id==c.Id); if(i<0)next.Categories.Add(c);else next.Categories[i]=c;
        // Une catégorie devenue sensible protège également ses annonces historiques.
        if(c.Sensible) foreach(var a in next.Annonces.Where(x=>x.CategorieId==c.Id)) { a.Sensible=true; if(a.Type==TypeAnnonce.Trouve)a.Depot=PointCollecte; }
        Save(next);
    }
    public void SaveZone(Zone z)
    {
        Require(Role.Administrateur); z=Copy(z); z.Nom=z.Nom.Trim();
        if(z.Nom.Length==0)throw new InvalidOperationException("Nom de zone obligatoire.");
        if(data.Zones.Any(x=>x.Id!=z.Id && x.Nom.Equals(z.Nom,StringComparison.OrdinalIgnoreCase)))throw new InvalidOperationException("Cette zone existe déjà.");
        var next=Copy(data); int i=next.Zones.FindIndex(x=>x.Id==z.Id); if(i<0)next.Zones.Add(z);else next.Zones[i]=z; Save(next);
    }
    public List<Annonce> List(TypeAnnonce type)
    {
        if(Session==null)throw new InvalidOperationException("Connectez-vous.");
        var list=Copy(data.Annonces.Where(x=>x.Type==type).OrderByDescending(x=>x.CreeLe).ToList());
        foreach(var a in list) { a.Questions.Clear(); a.Auteur=""; if(a.Sensible) { a.Photos.Clear(); a.Champs.Clear(); } }
        return list;
    }
    public void Validate(Annonce a)
    {
        Require(Role.Etudiant);
        var c=data.Categories.FirstOrDefault(x=>x.Id==a.CategorieId && x.Active) ?? throw new InvalidOperationException("Sélectionnez une catégorie active.");
        a.Sensible=c.Sensible;
        if(a.Description.Trim().Length==0 || a.Description.Length>1000)throw new InvalidOperationException("Description obligatoire (1 à 1000 caractères).");
        if(c.Sensible && System.Text.RegularExpressions.Regex.IsMatch(a.Description,@"[\w.+-]+@[\w.-]+\.[A-Za-z]{2,}|(?<!\d)\d{8}(?!\d)"))throw new InvalidOperationException("Retirez les coordonnées ou numéros personnels de la description.");
        if(a.DateObjet>DateTime.Now)throw new InvalidOperationException("La date ne peut pas être future.");
        if(a.ZoneId.HasValue && !data.Zones.Any(x=>x.Id==a.ZoneId && x.Active))throw new InvalidOperationException("Sélectionnez une zone active.");
        if(a.Photos.Count>3 || a.Photos.Any(p=>!Photos.Exists(p)))throw new InvalidOperationException("Photos invalides (3 maximum).");
        if(a.Type==TypeAnnonce.Trouve)
        {
            if(Items(c.SousCategories).Length>0 && !Items(c.SousCategories).Contains(a.SousCategorie))throw new InvalidOperationException("Choisissez une sous-catégorie.");
            if(!a.ZoneId.HasValue)throw new InvalidOperationException("La zone est obligatoire pour un objet trouvé.");
            if(a.Photos.Count<1)throw new InvalidOperationException("Ajoutez 1 à 3 photos.");
            if(a.Questions.Count<1 || a.Questions.Count>3 || a.Questions.Any(q=>string.IsNullOrWhiteSpace(q.Texte)||string.IsNullOrWhiteSpace(q.ReponseHash)))throw new InvalidOperationException("Renseignez 1 à 3 questions et leurs réponses.");
            if(c.Sensible)a.Depot=PointCollecte;
            if(a.Depot!=Garde && a.Depot!=PointCollecte)throw new InvalidOperationException("Choisissez le lieu de dépôt.");
        }
        else { if(a.Photos.Count>1)throw new InvalidOperationException("Une seule photo facultative pour un objet perdu."); a.Questions.Clear(); a.Depot=""; if(c.Sensible)a.Champs.Clear(); }
    }
    public void Publish(Annonce a)
    {
        var u=Require(Role.Etudiant); a=Copy(a);
        if(data.Annonces.Any(x=>x.Id==a.Id && x.Auteur==u.Login)) return; // reprise idempotente
        Validate(a); a.Auteur=u.Login; a.Statut="OPEN"; a.CreeLe=DateTime.Now; a.Description=a.Description.Trim();
        var next=Copy(data); next.Annonces.Add(a); Save(next);
    }
    private string DraftPath(TypeAnnonce type) => Path.Combine(root, "draft-"+Require(Role.Etudiant).Login+"-"+type+".json");
    public Brouillon? LoadDraft(TypeAnnonce t) { var p=DraftPath(t); return File.Exists(p)?JsonSerializer.Deserialize<Brouillon>(File.ReadAllText(p),json):null; }
    public void SaveDraft(Brouillon draft) => Write(DraftPath(draft.Annonce.Type),draft);
    public void ClearDraft(TypeAnnonce t) => File.Delete(DraftPath(t));
    public void DeleteUnreferenced(Photo photo)
    {
        if(data.Annonces.SelectMany(a=>a.Photos).Any(p=>p.Nom==photo.Nom))return;
        foreach(var file in Directory.EnumerateFiles(root,"draft-*.json"))
        {
            var draft=JsonSerializer.Deserialize<Brouillon>(File.ReadAllText(file),json);
            if(draft?.Annonce.Photos.Any(p=>p.Nom==photo.Nom)==true)return;
        }
        Photos.Delete(photo);
    }
    public bool IsPublished(Guid id) => data.Annonces.Any(x=>x.Id==id);
    // Optional, explicitly fictional local examples. Normal publication validation is reused.
    public void AddDemoExamples(string assets)
    {
        Require(Role.Etudiant);
        var electronics = data.Categories.FirstOrDefault(c=>c.Active && c.NomFr=="Électronique" && !c.Sensible);
        var school = data.Categories.FirstOrDefault(c=>c.Active && c.NomFr=="Fournitures scolaires" && !c.Sensible);
        var zone = data.Zones.FirstOrDefault(z=>z.Active && z.Nom=="Bibliothèque") ?? data.Zones.FirstOrDefault(z=>z.Active);
        if(electronics==null || school==null || zone==null)throw new InvalidOperationException("Les catégories et zones de démonstration doivent être actives.");
        void Add(string id, TypeAnnonce type, Categorie category, string sub, string description, string? image)
        {
            var guid=Guid.Parse(id);
            if(data.Annonces.Any(a=>a.Id==guid))return;
            var a=new Annonce{Id=guid,Type=type,CategorieId=category.Id,SousCategorie=Items(category.SousCategories).Contains(sub)?sub:Items(category.SousCategories).FirstOrDefault()??"",ZoneId=zone.Id,DateObjet=DateTime.Now.AddHours(-2),Description=description,Depot=PointCollecte};
            if(type==TypeAnnonce.Trouve)a.Questions.Add(new(){Texte="Quel signe distinctif possède cet objet ?",ReponseHash=Hash("exemple fictif")});
            try { if(image!=null)a.Photos.Add(Photos.Import(Path.Combine(assets,image))); Publish(a); }
            catch { foreach(var photo in a.Photos)DeleteUnreferenced(photo);throw; }
        }
        Add("e1eb0000-0000-4000-8000-000000000001",TypeAnnonce.Trouve,electronics,"Écouteurs","Casque audio noir. Exemple fictif : casque retrouvé près de la bibliothèque.","demo-casque.jpg");
        Add("e1eb0000-0000-4000-8000-000000000002",TypeAnnonce.Perdu,school,"Cahier","Cahier de cours bleu. Exemple fictif : perdu sur le campus.",null);
        Add("e1eb0000-0000-4000-8000-000000000003",TypeAnnonce.Trouve,electronics,"Téléphone","Téléphone Nokia. Exemple fictif : téléphone retrouvé sur une table.","demo-telephone.jpg");
    }
    private static Donnees Seed()
    {
        var d=new Donnees();
        d.Utilisateurs.Add(new(){Login="etudiant",Nom="Étudiant ITBS",Role=Role.Etudiant,MotDePasseHash=Hash("Etudiant123!")});
        d.Utilisateurs.Add(new(){Login="admin",Nom="Administration ITBS",Role=Role.Administrateur,MotDePasseHash=Hash("Admin123!")});
        void C(string fr,string ar,string en,string icon,bool sensitive,string sub,int days=30)=>d.Categories.Add(new(){NomFr=fr,NomAr=ar,NomEn=en,Icone=icon,Sensible=sensitive,SousCategories=sub,ConservationJours=days,ChampsSpecifiques=sensitive?"":"Couleur;Marque"});
        C("Documents et cartes","وثائق وبطاقات","Documents and cards","▤",true,"Carte étudiante;CIN;Autre",90);
        C("Clés","مفاتيح","Keys","⌘",true,"Clé;Trousseau;Autre");
        C("Portefeuille et sacs","محافظ وحقائب","Wallets and bags","▣",true,"Portefeuille;Sac;Autre");
        C("Électronique","إلكترونيات","Electronics","▣",false,"Téléphone;Ordinateur;Écouteurs;Autre");
        C("Vêtements","ملابس","Clothing","◇",false,"Veste;Pull;Autre");
        C("Accessoires","إكسسوارات","Accessories","◇",false,"Montre;Lunettes;Autre");
        C("Fournitures scolaires","أدوات مدرسية","School supplies","▤",false,"Cahier;Stylo;Autre");
        C("Bouteilles et boîtes","قوارير وعلب","Bottles and boxes","◇",false,"Bouteille;Boîte;Autre");
        C("Sport","رياضة","Sports","○",false,"Équipement;Autre");
        C("Autre","أخرى","Other","…",false,"Autre");
        foreach(var (n,t) in new[]{("Bloc A","Bloc"),("Bloc B","Bloc"),("Salle informatique","Salle"),("Cafétéria","Cafétéria"),("Bibliothèque","Bibliothèque"),("Parking","Parking")})d.Zones.Add(new(){Nom=n,Type=t});
        return d;
    }
}
