using System;
using System.Data;
using System.Windows;
using Microsoft.Data.SqlClient;

namespace POS_Inventario
{
    public partial class ReportesWindow : Window
    {
        public ReportesWindow()
        {
            InitializeComponent();
            CargarVentas();
            CargarCierres();
        }

        // --- LÓGICA DE LA PESTAÑA 1: VENTAS ---
        private void CargarVentas(string busqueda = "")
        {
            try
            {
                using (SqlConnection con = Conexion.ObtenerConexion())
                {
                    con.Open();
                    string query = @"SELECT IdVenta, FechaVenta, NCF, Subtotal, ITBIS, Total, MetodoPago 
                                     FROM Ventas";

                    if (!string.IsNullOrEmpty(busqueda))
                    {
                        query += " WHERE NCF LIKE @busca OR IdVenta LIKE @busca";
                    }

                    query += " ORDER BY FechaVenta DESC"; // Las más recientes primero

                    SqlCommand cmd = new SqlCommand(query, con);
                    if (!string.IsNullOrEmpty(busqueda))
                    {
                        cmd.Parameters.AddWithValue("@busca", "%" + busqueda + "%");
                    }

                    SqlDataAdapter da = new SqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    dgVentas.ItemsSource = dt.DefaultView;
                }
            }
            catch (Exception ex) { MessageBox.Show("Error al cargar ventas: " + ex.Message); }
        }

        private void txtBuscarFactura_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            CargarVentas(txtBuscarFactura.Text.Trim());
        }

        private void btnRefrescarVentas_Click(object sender, RoutedEventArgs e)
        {
            txtBuscarFactura.Clear();
            CargarVentas();
        }

        // --- LÓGICA DE LA PESTAÑA 2: CIERRES DE CAJA ---
        private void CargarCierres()
        {
            try
            {
                using (SqlConnection con = Conexion.ObtenerConexion())
                {
                    con.Open();
                    string query = @"SELECT IdCierre, FechaCierre, TotalVentas, MontoContado, Diferencia, Observaciones 
                                     FROM CierresCaja 
                                     ORDER BY FechaCierre DESC";

                    SqlDataAdapter da = new SqlDataAdapter(query, con);
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    dgCierres.ItemsSource = dt.DefaultView;
                }
            }
            catch (Exception ex) { MessageBox.Show("Error al cargar cierres: " + ex.Message); }
        }

        private void btnRefrescarCierres_Click(object sender, RoutedEventArgs e)
        {
            CargarCierres();
        }
    }
}