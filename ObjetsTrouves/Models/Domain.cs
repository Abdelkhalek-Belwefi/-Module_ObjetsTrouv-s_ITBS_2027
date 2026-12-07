namespace ObjetsTrouves.Models;
public enum Role { Etudiant, Administrateur }
public enum TypeAnnonce { Trouve, Perdu }
public sealed class Utilisateur
{
    public string Login { get; set; } = "";
    public string Nom { get; set; } = "";
    public Role Role { get; set; }
    public string MotDePasseHash { get; set; } = "";
}
public sealed class Categorie
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string NomFr { get; set; } = "";
    public string NomAr { get; set; } = "";
    public string NomEn { get; set; } = "";
    public string Icone { get; set; } = "";
    public bool Sensible { get; set; }
    public bool Active { get; set; } = true;
    public int ConservationJours { get; set; } = 30;
    public string SousCategories { get; set; } = "";
    public string ChampsSpecifiques { get; set; } = "";
    public override string ToString() => NomFr;
}
public sealed class Zone
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Nom { get; set; } = "";
    public string Type { get; set; } = "Autre";
    public bool Active { get; set; } = true;
    public override string ToString() => Nom;
}
public sealed class Photo
{
    public string Nom { get; set; } = "";
    public string Miniature { get; set; } = "";
    public override string ToString() => Nom;
}
public sealed class Question
{
    public string Texte { get; set; } = "";
    public string ReponseHash { get; set; } = "";
}
public sealed class Annonce
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public TypeAnnonce Type { get; set; }
    public string Auteur { get; set; } = "";
    public Guid CategorieId { get; set; }
    public string SousCategorie { get; set; } = "";
    public Guid? ZoneId { get; set; }
    public string Description { get; set; } = "";
    public DateTime DateObjet { get; set; } = DateTime.Now;
    public string Depot { get; set; } = "";
    public bool Sensible { get; set; }
    public string Statut { get; set; } = "OPEN";
    public DateTime CreeLe { get; set; } = DateTime.Now;
    public Dictionary<string,string> Champs { get; set; } = new();
    public List<Photo> Photos { get; set; } = new();
    public List<Question> Questions { get; set; } = new();
}
public sealed class Donnees
{
    public List<Utilisateur> Utilisateurs { get; set; } = new();
    public List<Categorie> Categories { get; set; } = new();
    public List<Zone> Zones { get; set; } = new();
    public List<Annonce> Annonces { get; set; } = new();
}
public sealed class Brouillon
{
    public Annonce Annonce { get; set; } = new();
    public bool EnvoiDemande { get; set; }
}
