using ObjetsTrouves.Models;
using System.Drawing.Imaging;
namespace ObjetsTrouves.Services;
internal static class SelfTests
{
    public static void Run()
    {
        string temp=Path.Combine(Path.GetTempPath(),"ObjetsTrouves-test-"+Guid.NewGuid().ToString("N"));
        var results=new List<string>();int failures=0;
        void Test(string label,Action body){try{body();results.Add("PASS | "+label);}catch(Exception e){results.Add("FAIL | "+label+" | "+e.Message);failures++;}}
        void Assert(bool value){if(!value)throw new Exception("Assertion non satisfaite.");}
        void Refused(Action body){try{body();}catch(InvalidOperationException){return;}throw new Exception("L'opération aurait dû être refusée.");}
        try
        {
            var s=new AppService(temp);
            Test("Construction des nouveaux contrôles WinForms",()=>{using var choice=new ObjetsTrouves.Forms.ChoiceForm();using var card=new ObjetsTrouves.Forms.AnnonceCard();using var dashboard=new ObjetsTrouves.Forms.DashboardForm();Assert(choice.Controls.Count>0&&card.Controls.Count>0&&dashboard.Controls.Count>0);});
            Test("Exemples fictifs facultatifs et idempotents",()=>{var demo=new AppService(Path.Combine(temp,"demo"));Assert(demo.Login("etudiant","Etudiant123!"));var assets=Path.Combine(AppContext.BaseDirectory,"Assets");demo.AddDemoExamples(assets);demo.AddDemoExamples(assets);Assert(demo.List(TypeAnnonce.Trouve).Count==2&&demo.List(TypeAnnonce.Perdu).Count==1);});
            Test("Identifiants incorrects",()=>Assert(!s.Login("etudiant","bad")));
            Test("Authentification étudiant",()=>Assert(s.Login("etudiant","Etudiant123!")));
            var normal=s.Categories().First(c=>!c.Sensible);var sensitive=s.Categories().First(c=>c.Sensible);var zone=s.Zones().First();
            Annonce Lost()=>new(){Type=TypeAnnonce.Perdu,CategorieId=normal.Id,Description="Sac bleu",DateObjet=DateTime.Now.AddMinutes(-1)};
            Annonce Found()=>new(){Type=TypeAnnonce.Trouve,CategorieId=normal.Id,SousCategorie=AppService.Items(normal.SousCategories).First(),ZoneId=zone.Id,Description="Objet bleu",Depot=AppService.Garde,DateObjet=DateTime.Now.AddMinutes(-1)};
            Test("Étudiant ne peut pas modifier le catalogue",()=>Refused(()=>s.SaveCategory(normal)));
            Test("Perdu sans photo, zone inconnue et statut OPEN",()=>{s.Publish(Lost());Assert(s.List(TypeAnnonce.Perdu).Single().Statut=="OPEN");});
            Test("Description vide refusée",()=>{var a=Lost();a.Description=" ";Refused(()=>s.Publish(a));});
            Test("Description trop longue refusée",()=>{var a=Lost();a.Description=new string('x',1001);Refused(()=>s.Publish(a));});
            Test("Date future refusée",()=>{var a=Lost();a.DateObjet=DateTime.Now.AddDays(1);Refused(()=>s.Publish(a));});
            Test("Trouvé sans photo refusé",()=>Refused(()=>s.Publish(Found())));
            Test("Faux type de fichier refusé",()=>Refused(()=>s.Photos.Import("fake jpg"u8.ToArray())));
            Test("Plus de 5 Mo refusé",()=>Refused(()=>s.Photos.Import(new byte[PhotoService.MaxBytes+1])));
            Photo? photo=null;
            Test("Compression et miniature JPEG",()=>{using var bitmap=new Bitmap(1600,800);using var stream=new MemoryStream();bitmap.Save(stream,ImageFormat.Jpeg);photo=s.Photos.Import(stream.ToArray());Assert(s.Photos.Exists(photo));using var preview=s.Photos.Preview(photo);Assert(preview.Width<=320&&preview.Height<=320);using var original=Image.FromFile(Path.Combine(temp,"photos",photo.Nom));Assert(original.Width==1280&&original.Height==640);});
            if(photo!=null){var p=photo;
            Test("Trouvé avec photo mais sans question refusé",()=>{var a=Found();a.Photos.Add(p);Refused(()=>s.Publish(a));});
            Test("Trouvé sensible, dépôt imposé et confidentialité",()=>{var a=Found();a.CategorieId=sensitive.Id;a.SousCategorie=AppService.Items(sensitive.SousCategories).First();a.Photos.Add(p);a.Questions.Add(new(){Texte="Quel signe ?",ReponseHash=AppService.Hash("signe unique")});s.Publish(a);var result=s.List(TypeAnnonce.Trouve).Single();Assert(result.Depot==AppService.PointCollecte&&result.Photos.Count==0&&result.Questions.Count==0&&result.Auteur=="");s.Publish(a);Assert(s.List(TypeAnnonce.Trouve).Count==1);});
            }
            Test("Réponse hachée avec sel et vérifiable",()=>{var h=AppService.Hash("test secret");Assert(h!=AppService.Hash("test secret")&&AppService.Check("test secret",h)&&!AppService.Check("incorrect",h));});
            Test("Brouillon persistant par type et reprise",()=>{var a=Lost();s.SaveDraft(new(){Annonce=a,EnvoiDemande=true});var r=s.LoadDraft(TypeAnnonce.Perdu);Assert(r?.Annonce.Id==a.Id&&r.EnvoiDemande);s.ClearDraft(TypeAnnonce.Perdu);Assert(s.LoadDraft(TypeAnnonce.Perdu)==null);});
            Test("Administrateur authentifié et déclaration interdite",()=>{Assert(s.Login("admin","Admin123!"));Refused(()=>s.Publish(Lost()));});
            Test("Catégorie en doublon refusée",()=>{var c=new Categorie{NomFr=normal.NomFr,NomAr="اختبار",NomEn="Test"};Refused(()=>s.SaveCategory(c));});
            Test("Créer et modifier catégorie et zone",()=>{var c=new Categorie{NomFr="Test",NomAr="اختبار",NomEn="Test"};s.SaveCategory(c);c.NomFr="Test modifié";s.SaveCategory(c);Assert(s.Categories(true).Any(x=>x.Id==c.Id&&x.NomFr==c.NomFr));var z=new Zone{Nom="Zone test",Type="Salle"};s.SaveZone(z);z.Nom="Zone test 2";s.SaveZone(z);Assert(s.Zones(true).Any(x=>x.Id==z.Id&&x.Nom==z.Nom));});
            Test("Désactivation sans suppression historique",()=>{normal.Active=false;s.SaveCategory(normal);zone.Active=false;s.SaveZone(zone);Assert(!s.Categories().Any(x=>x.Id==normal.Id)&&!s.Zones().Any(x=>x.Id==zone.Id));Assert(s.List(TypeAnnonce.Perdu).Count==1&&s.CategoryName(normal.Id)==normal.NomFr);Assert(s.Login("etudiant","Etudiant123!"));Refused(()=>s.Publish(Lost()));});
            Test("Persistance après redémarrage",()=>{var again=new AppService(temp);Assert(again.Login("etudiant","Etudiant123!")&&again.List(TypeAnnonce.Perdu).Count==1);});
        }
        catch(Exception e){results.Add("FAIL | Initialisation | "+e);failures++;}
        finally{try{Directory.Delete(temp,true);}catch{}}
        results.Add($"Bilan : {failures} échec(s). Date : {DateTime.Now:O}");
        string report=Path.Combine(AppContext.BaseDirectory,"rapport-tests.txt");File.WriteAllLines(report,results);
        Environment.ExitCode=failures==0?0:1;
    }
}
