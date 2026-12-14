
using StockCafeterias.Negocio.Servicios;

namespace StockCafeterias.Windows.Formularios;

public partial class FrmMenuPrincipal : Form
{
    private readonly UsuarioAutenticado _usuario;

    public FrmMenuPrincipal(UsuarioAutenticado usuario)
    {
        _usuario = usuario ??
            throw new ArgumentNullException(nameof(usuario));

        InitializeComponent();
        IsMdiContainer = true;
        WindowState = FormWindowState.Maximized;
        MdiChildActivate += (_, _) =>
        {
            pnlContenedor.Visible = ActiveMdiChild == null;
            if (ActiveMdiChild == null) pnlContenedor.BringToFront();
        };
    }

    private void FrmMenuPrincipal_Load(object sender, EventArgs e)
    {
        lblStatusFecha.Text = $"Fecha: {DateTime.Now:dd/MM/yyyy}";

        // Mostrar el usuario que inició sesión realmente.
        lblStatusUsuario.Text =
            $"Usuario activo: {_usuario.NombreUsuario} ({_usuario.Rol})";

        // Permisos según el rol.
        bool esAdministrador = _usuario.IdRol == 1;
        bool puedeMantenerStock = _usuario.IdRol is 1 or 2;

        btnProductos.Enabled = puedeMantenerStock;
        btnInsumos.Enabled = puedeMantenerStock;
        btnUsuarios.Enabled = esAdministrador;

        // Permiso para consultar el inventario.
        btnConsultaStock.Enabled = puedeMantenerStock;
        btnConsultaStock.ForeColor = puedeMantenerStock
            ? Color.White
            : Color.LightGray;


        // Deshabilitar también los botones de las tarjetas.
        btnCardProductos.Enabled = puedeMantenerStock;
        btnCardInsumos.Enabled = puedeMantenerStock;
        btnCardUsuarios.Enabled = esAdministrador;

        // Mostrar en gris las tarjetas sin permiso.
        if (!puedeMantenerStock)
        {
            btnCardProductos.BackColor = Color.LightGray;
            btnCardInsumos.BackColor = Color.LightGray;
        }

        if (!esAdministrador)
        {
            btnCardUsuarios.BackColor = Color.LightGray;
        }

        // Atenuar las opciones del menú lateral.
        btnProductos.ForeColor = puedeMantenerStock
            ? Color.White : Color.LightGray;

        btnInsumos.ForeColor = puedeMantenerStock
            ? Color.White : Color.LightGray;

        btnUsuarios.ForeColor = esAdministrador
            ? Color.White : Color.LightGray;

    }

    private void btnProductos_Click(object sender, EventArgs e)
    {
        if (_usuario.IdRol is not (1 or 2)) return;

        AbrirHijo<FrmProducto>();
    }

    private void btnInsumos_Click(object sender, EventArgs e)
    {
        if (_usuario.IdRol is not (1 or 2)) return;

        AbrirHijo<FrmInsumo>();
    }

    private void btnUsuarios_Click(object sender, EventArgs e)
    {
        if (_usuario.IdRol != 1) return;

        AbrirHijo<FrmUsuario>();
    }

    private void AbrirHijo<T>() where T : Form, new()
    {
        var abierto = MdiChildren.OfType<T>().FirstOrDefault();
        if (abierto != null) { abierto.Activate(); return; }
        pnlContenedor.Visible = false;
        var hijo = new T { MdiParent = this, StartPosition = FormStartPosition.Manual };
        hijo.Show();
        hijo.WindowState = FormWindowState.Maximized;
    }

    private void btnSalir_Click(object sender, EventArgs e)
    {
        var resp = MessageBox.Show(
            "¿Desea salir del sistema StockCafeterias?",
            "Confirmación",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (resp == DialogResult.Yes)
        {
            Application.Exit();
        }
    }

    private void btnConsultaStock_Click(object sender, EventArgs e)
    {
        if (_usuario.IdRol is not (1 or 2))
            return;

        AbrirHijo<FrmConsultaStockLocal>();
    }
}
