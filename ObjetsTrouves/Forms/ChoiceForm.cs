using ObjetsTrouves.Models;
namespace ObjetsTrouves.Forms;
public partial class ChoiceForm : Form
{
    public TypeAnnonce SelectedType { get; private set; }
    public ChoiceForm()
    {
        InitializeComponent();
        btnLost.Click += (_,_) => Pick(TypeAnnonce.Perdu);
        btnFound.Click += (_,_) => Pick(TypeAnnonce.Trouve);
        lostIcon.Click += (_,_) => Pick(TypeAnnonce.Perdu); foundIcon.Click += (_,_) => Pick(TypeAnnonce.Trouve);
        Ui.Round(lostIcon,9); Ui.Round(foundIcon,9);
        btnClose.DialogResult = DialogResult.Cancel;
        CancelButton = btnClose;
        Ui.Round(icon, 12); Ui.Round(btnLost, 14); Ui.Round(btnFound, 14); Ui.Round(warning, 10);
    }
    private void Pick(TypeAnnonce type) { SelectedType = type; DialogResult = DialogResult.OK; Close(); }
}
