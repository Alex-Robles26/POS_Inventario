using System;
using System.Collections.Generic;
using System.Data;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Data.SqlClient;

namespace POS_Inventario
{
    public partial class CajaWindow : Window
    {
        DataTable carrito = new DataTable();
        decimal subtotalVenta = 0, itbisVenta = 0, totalVenta = 0;

        int? idClienteActual = null;
        string nombreClienteActual = "Consumidor Final";
        string rncClienteActual = "N/A";
        string nombreCajero = "Administrador";

        public CajaWindow()
        {
            InitializeComponent();
            if (carrito.Columns.Count == 0)
            {
                carrito.Columns.Add("IdProducto", typeof(int));
                carrito.Columns.Add("Nombre", typeof(string));
                carrito.Columns.Add("Precio", typeof(decimal));
                carrito.Columns.Add("Cantidad", typeof(int));
                carrito.Columns.Add("Subtotal", typeof(decimal));
            }
            dgCarrito.ItemsSource = carrito.DefaultView;

            // Atajos de teclado
            this.KeyDown += (s, e) => {
                if (e.Key == Key.F2) btnListar_Click(null, null);
                if (e.Key == Key.F5) btnCobrar_Click(null, null);
            };
        }

        private void txtBusquedaCliente_TextChanged(object sender, TextChangedEventArgs e)
        {
            TextBox tb = sender as TextBox;
            string n = Regex.Replace(tb.Text, "[^0-9]", "");
            string f = n;
            if (n.Length > 3 && n.Length <= 10) f = n.Insert(3, "-");
            else if (n.Length > 10) f = n.Insert(3, "-").Insert(11, "-");
            if (tb.Text != f) { tb.Text = f; tb.SelectionStart = f.Length; }
        }

        private void BuscarCliente(string busca)
        {
            if (string.IsNullOrEmpty(busca)) { RestablecerCliente(); return; }
            try
            {
                using (SqlConnection con = Conexion.ObtenerConexion())
                {
                    con.Open();
                    SqlCommand cmd = new SqlCommand("SELECT IdCliente, Nombre, CedulaRNC FROM Clientes WHERE CedulaRNC = @c", con);
                    cmd.Parameters.AddWithValue("@c", busca);
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            idClienteActual = (int)r["IdCliente"];
                            nombreClienteActual = r["Nombre"].ToString();
                            rncClienteActual = r["CedulaRNC"].ToString();
                            lblNombreCliente.Text = nombreClienteActual;

                            // LÓGICA MONICA: Si tiene RNC, sugerir Crédito Fiscal automáticamente
                            if (rncClienteActual != "N/A") cmbTipoNCF.SelectedIndex = 1;
                        }
                        else
                        {
                            MessageBox.Show("Cliente no encontrado.");
                            RestablecerCliente();
                        }
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private void txtBusquedaCliente_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) BuscarCliente(txtBusquedaCliente.Text.Trim());
        }

        private void btnNuevoCliente_Click(object sender, RoutedEventArgs e)
        {
            AgregarClienteCajaWindow win = new AgregarClienteCajaWindow { Owner = this };
            if (win.ShowDialog() == true)
            {
                txtBusquedaCliente.Text = win.CedulaCreada;
                BuscarCliente(win.CedulaCreada);
            }
        }

        private void RestablecerCliente()
        {
            idClienteActual = null;
            nombreClienteActual = "Consumidor Final";
            rncClienteActual = "N/A";
            lblNombreCliente.Text = nombreClienteActual;
            txtBusquedaCliente.Clear();
            cmbTipoNCF.SelectedIndex = 0; // Volver a Consumidor Final
        }

        private void btnAgregar_Click(object sender, RoutedEventArgs e) => EjecutarBusqueda(txtBusqueda.Text.Trim());
        private void btnListar_Click(object sender, RoutedEventArgs e) => EjecutarBusqueda("");

        private void EjecutarBusqueda(string busca)
        {
            try
            {
                using (SqlConnection con = Conexion.ObtenerConexion())
                {
                    con.Open();
                    string q = "SELECT IdProducto, Nombre, Precio, Stock FROM Productos";
                    if (!string.IsNullOrEmpty(busca)) q += " WHERE CodigoBarras=@b OR Nombre LIKE @n";
                    SqlCommand cmd = new SqlCommand(q, con);
                    if (!string.IsNullOrEmpty(busca)) { cmd.Parameters.AddWithValue("@b", busca); cmd.Parameters.AddWithValue("@n", "%" + busca + "%"); }
                    SqlDataAdapter da = new SqlDataAdapter(cmd);
                    DataTable dt = new DataTable(); da.Fill(dt);
                    if (dt.Rows.Count == 1 && !string.IsNullOrEmpty(busca))
                    {
                        DataRow r = dt.Rows[0];
                        AgregarAlCarrito((int)r["IdProducto"], r["Nombre"].ToString(), (decimal)r["Precio"], (int)r["Stock"]);
                    }
                    else if (dt.Rows.Count > 0)
                    {
                        List<ProductoDTO> lista = new List<ProductoDTO>();
                        foreach (DataRow r in dt.Rows) lista.Add(new ProductoDTO { IdProducto = (int)r["IdProducto"], Nombre = r["Nombre"].ToString(), Precio = (decimal)r["Precio"], Stock = (int)r["Stock"] });
                        SeleccionarProductoWindow win = new SeleccionarProductoWindow(lista) { Owner = this };
                        if (win.ShowDialog() == true) AgregarAlCarrito(win.ProductoSeleccionado.IdProducto, win.ProductoSeleccionado.Nombre, win.ProductoSeleccionado.Precio, win.ProductoSeleccionado.Stock);
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private void AgregarAlCarrito(int id, string nombre, decimal precio, int stock)
        {
            if (stock <= 0) { MessageBox.Show("Sin stock."); return; }
            bool ex = false;
            foreach (DataRow r in carrito.Rows)
            {
                if ((int)r["IdProducto"] == id)
                {
                    int nc = (int)r["Cantidad"] + 1;
                    if (nc > stock) { MessageBox.Show("Stock insuficiente."); return; }
                    r["Cantidad"] = nc; r["Subtotal"] = nc * precio; ex = true; break;
                }
            }
            if (!ex) carrito.Rows.Add(id, nombre, precio, 1, precio);
            CalcularTotal(); txtBusqueda.Clear(); txtBusqueda.Focus();
        }

        private void btnEliminar_Click(object sender, RoutedEventArgs e)
        {
            if (dgCarrito.SelectedItem is DataRowView row) { carrito.Rows.Remove(row.Row); CalcularTotal(); }
        }

        private void chkItbis_Click(object sender, RoutedEventArgs e) => CalcularTotal();

        private void CalcularTotal()
        {
            subtotalVenta = 0;
            foreach (DataRow r in carrito.Rows) subtotalVenta += Convert.ToDecimal(r["Subtotal"]);
            itbisVenta = (chkItbis.IsChecked == true) ? subtotalVenta * 0.18m : 0;
            totalVenta = subtotalVenta + itbisVenta;
            lblSubtotal.Text = $"RD$ {subtotalVenta:N2}";
            lblItbis.Text = $"RD$ {itbisVenta:N2}";
            lblTotal.Text = $"RD$ {totalVenta:N2}";
            CalcularCambio();
        }

        private void txtEfectivoRecibido_TextChanged(object sender, TextChangedEventArgs e) => CalcularCambio();

        private void CalcularCambio()
        {
            if (decimal.TryParse(txtEfectivoRecibido.Text, out decimal rec))
            {
                decimal cam = rec - totalVenta;
                lblCambio.Text = $"RD$ {cam:N2}";
                lblCambio.Foreground = cam < 0 ? Brushes.Red : Brushes.DarkGreen;
            }
            else { lblCambio.Text = "RD$ 0.00"; lblCambio.Foreground = Brushes.Gray; }
        }

        // --- LÓGICA DE COBRO CON NCF ---
        private void btnCobrar_Click(object sender, RoutedEventArgs e)
        {
            if (carrito.Rows.Count == 0) return;
            string metodo = ((ComboBoxItem)cmbMetodoPago.SelectedItem).Content.ToString();
            decimal rec = 0; decimal.TryParse(txtEfectivoRecibido.Text, out rec);

            if (metodo == "Efectivo" && rec < totalVenta) { MessageBox.Show("Pago insuficiente."); return; }

            try
            {
                using (SqlConnection con = Conexion.ObtenerConexion())
                {
                    con.Open();
                    SqlTransaction trans = con.BeginTransaction();
                    try
                    {
                        // 1. GENERAR NCF DENTRO DE LA TRANSACCIÓN
                        int idTipoNCF = Convert.ToInt32(((ComboBoxItem)cmbTipoNCF.SelectedItem).Tag);
                        string ncfGenerado = GenerarNCF(idTipoNCF, con, trans);

                        // 2. INSERTAR VENTA
                        string qV = @"INSERT INTO Ventas (Total, MetodoPago, PagoCon, Cambio, IdCliente, Subtotal, ITBIS, NCF) 
                                     OUTPUT INSERTED.IdVenta 
                                     VALUES (@t, @m, @p, @c, @ic, @s, @i, @ncf)";
                        SqlCommand cmdV = new SqlCommand(qV, con, trans);
                        cmdV.Parameters.AddWithValue("@t", totalVenta);
                        cmdV.Parameters.AddWithValue("@m", metodo);
                        cmdV.Parameters.AddWithValue("@p", rec);
                        cmdV.Parameters.AddWithValue("@c", (rec - totalVenta) > 0 ? (rec - totalVenta) : 0);
                        cmdV.Parameters.AddWithValue("@ic", (object)idClienteActual ?? DBNull.Value);
                        cmdV.Parameters.AddWithValue("@s", subtotalVenta);
                        cmdV.Parameters.AddWithValue("@i", itbisVenta);
                        cmdV.Parameters.AddWithValue("@ncf", ncfGenerado);
                        int idV = (int)cmdV.ExecuteScalar();

                        // 3. DETALLES Y STOCK
                        foreach (DataRow r in carrito.Rows)
                        {
                            string qD = "INSERT INTO DetalleVentas (IdVenta, IdProducto, Cantidad, PrecioUnitario, Subtotal) VALUES (@idV, @idP, @cant, @prec, @sub)";
                            SqlCommand cmdD = new SqlCommand(qD, con, trans);
                            cmdD.Parameters.AddWithValue("@idV", idV);
                            cmdD.Parameters.AddWithValue("@idP", r["IdProducto"]);
                            cmdD.Parameters.AddWithValue("@cant", r["Cantidad"]);
                            cmdD.Parameters.AddWithValue("@prec", r["Precio"]);
                            cmdD.Parameters.AddWithValue("@sub", r["Subtotal"]);
                            cmdD.ExecuteNonQuery();

                            new SqlCommand($"UPDATE Productos SET Stock = Stock - {r["Cantidad"]} WHERE IdProducto = {r["IdProducto"]}", con, trans).ExecuteNonQuery();
                        }

                        trans.Commit();

                        MessageBoxResult res = MessageBox.Show($"Venta exitosa!\nNCF: {ncfGenerado}\n¿Deseas imprimir?", "Éxito", MessageBoxButton.YesNo);
                        if (res == MessageBoxResult.Yes) ImprimirTicket(idV, subtotalVenta, itbisVenta, totalVenta, carrito.Copy(), metodo, rec, (rec - totalVenta), nombreClienteActual, rncClienteActual, ncfGenerado);

                        carrito.Clear(); CalcularTotal(); txtEfectivoRecibido.Clear(); RestablecerCliente();
                    }
                    catch (Exception ex) { trans.Rollback(); MessageBox.Show("Error: " + ex.Message); }
                }
            }
            catch (Exception ex) { MessageBox.Show("Error DB: " + ex.Message); }
        }

        private string GenerarNCF(int idTipo, SqlConnection con, SqlTransaction trans)
        {
            // Consultamos la secuencia actual
            SqlCommand cmd = new SqlCommand("SELECT Prefijo, SecuenciaActual FROM ConfiguracionNCF WHERE IdTipo = @id", con, trans);
            cmd.Parameters.AddWithValue("@id", idTipo);

            using (SqlDataReader r = cmd.ExecuteReader())
            {
                if (r.Read())
                {
                    string prefijo = r["Prefijo"].ToString();
                    int secuencia = Convert.ToInt32(r["SecuenciaActual"]);

                    // Formateamos: B01 + 8 ceros a la izquierda (ej: B0100000001)
                    string ncf = prefijo + secuencia.ToString("D8");

                    r.Close(); // Cerramos reader para poder actualizar

                    // Actualizamos la base de datos para la próxima venta
                    new SqlCommand($"UPDATE ConfiguracionNCF SET SecuenciaActual = SecuenciaActual + 1 WHERE IdTipo = {idTipo}", con, trans).ExecuteNonQuery();

                    return ncf;
                }
            }
            return "ERROR-NCF";
        }

        private void ImprimirTicket(int idV, decimal sub, decimal tax, decimal tot, DataTable dt, string m, decimal p, decimal c, string cli, string rnc, string ncf)
        {
            PrintDialog pd = new PrintDialog();
            if (pd.ShowDialog() == true)
            {
                FlowDocument doc = new FlowDocument { PagePadding = new Thickness(10), FontFamily = new FontFamily("Courier New"), FontSize = 12 };
                doc.Blocks.Add(new Paragraph(new Run("=== MI NEGOCIO POS ===")) { TextAlignment = TextAlignment.Center, FontWeight = FontWeights.Bold });
                doc.Blocks.Add(new Paragraph(new Run("AV. PRINCIPAL #123, SANTO DOMINGO")) { TextAlignment = TextAlignment.Center, FontSize = 10 });
                doc.Blocks.Add(new Paragraph(new Run(new string('-', 40))) { TextAlignment = TextAlignment.Center });

                doc.Blocks.Add(new Paragraph(new Run($"FACTURA #: {idV}\t{DateTime.Now:dd/MM/yyyy}")));
                doc.Blocks.Add(new Paragraph(new Run($"NCF: {ncf}")) { FontWeight = FontWeights.Bold }); // ¡NCF EN EL TICKET!
                doc.Blocks.Add(new Paragraph(new Run($"CLIENTE: {cli}\nNCF/RNC: {rnc}")));
                doc.Blocks.Add(new Paragraph(new Run(new string('-', 40))) { TextAlignment = TextAlignment.Center });

                foreach (DataRow r in dt.Rows)
                {
                    string n = r["Nombre"].ToString();
                    if (n.Length > 18) n = n.Substring(0, 15) + "...";
                    doc.Blocks.Add(new Paragraph(new Run(string.Format("{0,-6} {1,-20} {2,10:N2}", r["Cantidad"], n, r["Subtotal"]))) { Margin = new Thickness(0) });
                }

                doc.Blocks.Add(new Paragraph(new Run(new string('-', 40))) { TextAlignment = TextAlignment.Center });
                doc.Blocks.Add(new Paragraph(new Run($"\tSUBTOTAL: RD$ {sub:N2}")));
                if (tax > 0) doc.Blocks.Add(new Paragraph(new Run($"\tITBIS:    RD$ {tax:N2}")));
                doc.Blocks.Add(new Paragraph(new Run($"\tTOTAL:    RD$ {tot:N2}")) { FontWeight = FontWeights.Bold });
                doc.Blocks.Add(new Paragraph(new Run(new string('=', 40))) { TextAlignment = TextAlignment.Center });
                doc.Blocks.Add(new Paragraph(new Run($"RECIBIDO: {p:N2}\tCAMBIO: {c:N2}")));

                pd.PrintDocument(((IDocumentPaginatorSource)doc).DocumentPaginator, "Ticket");
            }
        }

        private void txtBusqueda_KeyDown(object sender, KeyEventArgs e) { if (e.Key == Key.Enter) btnAgregar_Click(null, null); }
    }
}