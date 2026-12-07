using ObjetsTrouves.Models;
using ObjetsTrouves.Services;
namespace ObjetsTrouves.Forms;
public partial class AnnonceCard : UserControl
{
    public AnnonceCard()
    {
        InitializeComponent();
        placeholder.BringToFront(); badge.BringToFront();
        Ui.Round(this, 12); Ui.Round(badge, 7); Ui.Round(btnDetails, 7);
        Resize += (_,_) => LayoutCard();
        LayoutCard();
    }
    private void LayoutCard()
    {
        int w = Math.Max(40, ClientSize.Width-28);
        photo.Width = ClientSize.Width;
        placeholder.Width = w;
        category.Width = title.Width = desc.Width = meta.Width = btnDetails.Width = w;
    }
    public void Bind(AppService app, Annonce item, Action open)
    {
        bool found = item.Type == TypeAnnonce.Trouve;
        badge.Text = found ? "Trouvé" : "Perdu";
        badge.BackColor = found ? Color.FromArgb(229,246,237) : Color.FromArgb(253,241,222);
        badge.ForeColor = found ? Color.FromArgb(18,119,87) : Color.FromArgb(161,102,24);
        category.Text = app.CategoryName(item.CategorieId).ToUpperInvariant();
        string first = item.Description.Replace('\r',' ').Replace('\n',' ').Split('.')[0].Trim();
        title.Text = first.Length > 37 ? first[..34] + "…" : first;
        if (title.Text.Length == 0) title.Text = string.IsNullOrWhiteSpace(item.SousCategorie) ? "Objet déclaré" : item.SousCategorie;
        title.AutoEllipsis = true; desc.Text = item.Description; desc.AutoEllipsis = true;
        meta.Text = $"⌖ {app.ZoneName(item.ZoneId)}  ·  {item.DateObjet:dd/MM/yy HH:mm}"; meta.AutoEllipsis = true;
        placeholder.Text = item.Sensible ? "Objet sensible · photo privée" : "Aucune photo";
        if (!item.Sensible && item.Photos.Count > 0)
        {
            try { Ui.Image(photo, app.Photos.Preview(item.Photos[0])); placeholder.Visible = false; }
            catch { placeholder.Text = "Photo indisponible"; }
        }
        btnDetails.Click += (_,_) => open();
    }
}
