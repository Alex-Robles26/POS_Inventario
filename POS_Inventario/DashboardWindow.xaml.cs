using System;
using System.Collections.Generic;
using System.Data;
using System.Windows;
using Microsoft.Data.SqlClient;

namespace POS_Inventario
{
    public partial class DashboardWindow : Window
    {
        private string nombreActual;
        private string rolActual;

        public DashboardWindow(string nombre, string rol)
        {
            InitializeComponent();
            nombreActual = nombre;
            rolActual = rol;

            lblBienvenida.Text = $"Hola, {nombreActual}";

            // Seguridad: Si es cajero, ocultar opciones sensibles
            if (rolActual == "Cajero")
            {
                btnIrInventario.Visibility = Visibility.Collapsed;
                btnIrUsuarios.Visibility = Visibility.Collapsed;
                btnIrReportes.Visibility = Visibility.Collapsed;
            }

            ActualizarTodo();
        }

        private void ActualizarTodo()
        {
            VerificarStockBajo();
            CargarVentasHoy();
            CargarTopProductos();
        }

        private void VerificarStockBajo()
        {
            try
            {
                using (SqlConnection con = Conexion.ObtenerConexion())
                {
                    con.Open();
                    string query = "SELECT Nombre FROM Productos WHERE Stock <= StockMinimo";
                    SqlCommand cmd = new SqlCommand(query, con);

                    List<string> productosBajos = new List<string>();

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            productosBajos.Add(reader["Nombre"].ToString());
                        }
                    }

                    if (productosBajos.Count > 0)
                    {
                        brdAlerta.Visibility = Visibility.Visible;
                        string listaNombres = string.Join(", ", productosBajos);
                        lblAlertaStock.Text = $"⚠️ ATENCIÓN: Bajo stock en -> {listaNombres}";
                    }
                    else
                    {
                        brdAlerta.Visibility = Visibility.Collapsed;
                    }
                }
            }
            catch (Exception ex)
            {
                // Silenciado intencionalmente para no interrumpir el flujo visual
            }
        }

        private void CargarVentasHoy()
        {
            try
            {
                using (SqlConnection con = Conexion.ObtenerConexion())
                {
                    con.Open();
                    string q = "SELECT SUM(Total) FROM Ventas WHERE CAST(FechaVenta AS DATE) = CAST(GETDATE() AS DATE)";
                    SqlCommand cmd = new SqlCommand(q, con);
                    object res = cmd.ExecuteScalar();

                    decimal total = (res != DBNull.Value) ? Convert.ToDecimal(res) : 0;
                    lblVentasHoy.Text = "RD$ " + total.ToString("N2");
                }
            }
            catch (Exception ex) { }
        }

        private void CargarTopProductos()
        {
            try
            {
                using (SqlConnection con = Conexion.ObtenerConexion())
                {
                    con.Open();
                    string q = @"SELECT TOP 3 p.Nombre, SUM(d.Cantidad) as TotalVendido 
                                 FROM DetalleVentas d INNER JOIN Productos p ON d.IdProducto = p.IdProducto 
                                 GROUP BY p.Nombre ORDER BY TotalVendido DESC";

                    SqlDataAdapter da = new SqlDataAdapter(q, con);
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    lstTopProductos.ItemsSource = dt.DefaultView;
                }
            }
            catch (Exception ex) { }
        }

        // --- NAVEGACIÓN ---
        private void btnIrCaja_Click(object sender, RoutedEventArgs e) => EjecutarVentana(new CajaWindow());

        private void btnIrInventario_Click(object sender, RoutedEventArgs e) => EjecutarVentana(new MainWindow());

        private void btnIrClientes_Click(object sender, RoutedEventArgs e) => EjecutarVentana(new ClientesWindow());

        // --- NUEVO: ACCESO AL CIERRE DE CAJA ---
        private void btnIrCierre_Click(object sender, RoutedEventArgs e)
        {
            CierreCajaWindow win = new CierreCajaWindow();
            win.Owner = this;

            this.Hide();
            win.ShowDialog();

            // Al volver del cierre, refrescamos los datos de la pantalla principal
            ActualizarTodo();
            this.Show();
        }

       
        private void btnIrReportes_Click(object sender, RoutedEventArgs e)
        {
            EjecutarVentana(new ReportesWindow());
        }

        private void btnIrUsuarios_Click(object sender, RoutedEventArgs e)
        {
            EjecutarVentana(new UsuariosWindow());
        }
        private void EjecutarVentana(Window v)
        {
            // 1. La nueva ventana hereda si el Dashboard está Maximizado o Normal
            v.WindowState = this.WindowState;

            // 2. Si está Normal, copiamos el tamaño exacto y la posición para que no brinque
            if (this.WindowState == WindowState.Normal)
            {
                v.Width = this.Width;
                v.Height = this.Height;
                v.WindowStartupLocation = WindowStartupLocation.Manual;
                v.Top = this.Top;
                v.Left = this.Left;
            }

            this.Hide();
            v.ShowDialog();

            // 3. Al regresar, el Dashboard hereda cómo el usuario dejó la ventana de la que viene
            this.WindowState = v.WindowState;

            if (v.WindowState == WindowState.Normal)
            {
                this.Width = v.Width;
                this.Height = v.Height;
                this.Top = v.Top;
                this.Left = v.Left;
                this.WindowStartupLocation = WindowStartupLocation.Manual;
            }

            ActualizarTodo();
            this.Show();
        }

        private void btnCerrarSesion_Click(object sender, RoutedEventArgs e)
        {
            // 1. Instanciamos y abrimos la ventana de Login nuevamente
            LoginWindow login = new LoginWindow();
            login.Show();

            // 2. Cerramos el Dashboard actual
            this.Close();
        }
    }
}