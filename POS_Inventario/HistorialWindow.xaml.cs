using System;
using System.Data;
using System.Windows;
using Microsoft.Data.SqlClient;
using Microsoft.Win32;
using ClosedXML.Excel;

namespace POS_Inventario
{
    public partial class HistorialWindow : Window
    {
        public HistorialWindow()
        {
            InitializeComponent();
            // Por defecto, mostramos las ventas de hoy
            dpDesde.SelectedDate = DateTime.Now;
            dpHasta.SelectedDate = DateTime.Now;
            CargarVentasFiltradas();
        }

        private void CargarVentasFiltradas()
        {
            try
            {
                using (SqlConnection con = Conexion.ObtenerConexion())
                {
                    con.Open();
                    // Query con parámetros de fecha
                    string query = @"SELECT IdVenta AS 'Nro Ticket', FechaVenta AS 'Fecha', Total 
                                     FROM Ventas 
                                     WHERE FechaVenta >= @inicio AND FechaVenta < @fin 
                                     ORDER BY FechaVenta DESC";

                    SqlCommand cmd = new SqlCommand(query, con);

                    // Aseguramos que tome desde las 00:00 del primer día hasta las 00:00 del día siguiente al final
                    DateTime inicio = dpDesde.SelectedDate ?? DateTime.MinValue;
                    DateTime fin = (dpHasta.SelectedDate ?? DateTime.MaxValue).AddDays(1);

                    cmd.Parameters.AddWithValue("@inicio", inicio);
                    cmd.Parameters.AddWithValue("@fin", fin);

                    SqlDataAdapter da = new SqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    dgVentas.ItemsSource = dt.DefaultView;
                }
            }
            catch (Exception ex) { MessageBox.Show("Error: " + ex.Message); }
        }

        private void btnBuscar_Click(object sender, RoutedEventArgs e) => CargarVentasFiltradas();

        private void btnLimpiar_Click(object sender, RoutedEventArgs e)
        {
            // Resetear a "ver todo" cargando una fecha muy antigua hasta hoy
            dpDesde.SelectedDate = new DateTime(2000, 1, 1);
            dpHasta.SelectedDate = DateTime.Now;
            CargarVentasFiltradas();
        }

        private void dgVentas_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (dgVentas.SelectedItem is DataRowView row)
            {
                CargarDetalles(Convert.ToInt32(row["Nro Ticket"]));
            }
        }

        private void CargarDetalles(int idVenta)
        {
            try
            {
                using (SqlConnection con = Conexion.ObtenerConexion())
                {
                    con.Open();
                    string query = @"SELECT p.Nombre AS 'Producto', d.Cantidad, d.PrecioUnitario, d.Subtotal 
                                     FROM DetalleVentas d INNER JOIN Productos p ON d.IdProducto = p.IdProducto 
                                     WHERE d.IdVenta = @id";
                    SqlCommand cmd = new SqlCommand(query, con);
                    cmd.Parameters.AddWithValue("@id", idVenta);
                    SqlDataAdapter da = new SqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    dgDetalles.ItemsSource = dt.DefaultView;
                }
            }
            catch (Exception ex) { MessageBox.Show("Error: " + ex.Message); }
        }

        private void btnExportar_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                DataTable dt = ((DataView)dgVentas.ItemsSource).ToTable();
                if (dt.Rows.Count == 0) { MessageBox.Show("No hay datos en el rango seleccionado."); return; }

                SaveFileDialog sfd = new SaveFileDialog();
                sfd.Filter = "Excel Workbook (*.xlsx)|*.xlsx";
                sfd.FileName = $"Reporte_Ventas_{DateTime.Now:yyyyMMdd}";

                if (sfd.ShowDialog() == true)
                {
                    using (XLWorkbook wb = new XLWorkbook())
                    {
                        var ws = wb.Worksheets.Add(dt, "Ventas Filtradas");
                        ws.Cell(1, 1).Value = $"Reporte del {dpDesde.SelectedDate:dd/MM/yyyy} al {dpHasta.SelectedDate:dd/MM/yyyy}";
                        ws.Columns().AdjustToContents();
                        wb.SaveAs(sfd.FileName);
                    }
                    MessageBox.Show("Exportación exitosa.");
                }
            }
            catch (Exception ex) { MessageBox.Show("Error al exportar: " + ex.Message); }
        }
    }
}