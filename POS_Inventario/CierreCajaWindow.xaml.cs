using System;
using System.Data;
using System.Windows;
using Microsoft.Data.SqlClient;
using System.Windows.Media;

namespace POS_Inventario
{
    public partial class CierreCajaWindow : Window
    {
        decimal sEfectivo = 0, sTarjeta = 0, sTransfer = 0, sITBIS = 0, sTotal = 0;

        public CierreCajaWindow()
        {
            InitializeComponent();
            CalcularResumenDelDia();
        }

        private void CalcularResumenDelDia()
        {
            try
            {
                using (SqlConnection con = Conexion.ObtenerConexion())
                {
                    con.Open();
                    // Consultamos todas las ventas del día actual
                    string query = @"SELECT MetodoPago, SUM(Subtotal + ITBIS) as Total, SUM(ITBIS) as Itbis 
                                     FROM Ventas 
                                     WHERE CAST(FechaVenta AS DATE) = CAST(GETDATE() AS DATE)
                                     GROUP BY MetodoPago";

                    SqlCommand cmd = new SqlCommand(query, con);
                    SqlDataReader r = cmd.ExecuteReader();

                    while (r.Read())
                    {
                        string metodo = r["MetodoPago"].ToString();
                        decimal monto = Convert.ToDecimal(r["Total"]);
                        sITBIS += Convert.ToDecimal(r["Itbis"]);
                        sTotal += monto;

                        if (metodo == "Efectivo") sEfectivo = monto;
                        else if (metodo == "Tarjeta") sTarjeta = monto;
                        else if (metodo == "Transferencia") sTransfer = monto;
                    }

                    // Mostrar en pantalla
                    txtSisEfectivo.Text = $"RD$ {sEfectivo:N2}";
                    txtSisTarjeta.Text = $"RD$ {sTarjeta:N2}";
                    txtSisTransfer.Text = $"RD$ {sTransfer:N2}";
                    txtSisITBIS.Text = $"RD$ {sITBIS:N2}";
                    txtSisTotal.Text = $"RD$ {sTotal:N2}";
                }
            }
            catch (Exception ex) { MessageBox.Show("Error al resumir: " + ex.Message); }
        }

        private void txtMontoContado_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            CalcularDiferencia();
        }

        private void CalcularDiferencia()
        {
            decimal.TryParse(txtFondoInicial.Text, out decimal fondo);
            decimal.TryParse(txtMontoContado.Text, out decimal contado);

            // La diferencia solo se calcula sobre el efectivo, que es lo que se cuenta físicamente
            decimal esperado = fondo + sEfectivo;
            decimal diferencia = contado - esperado;

            lblDiferencia.Text = $"RD$ {diferencia:N2}";

            if (diferencia == 0) lblDiferencia.Foreground = Brushes.DarkGreen;
            else if (diferencia < 0) lblDiferencia.Foreground = Brushes.Red; // Faltante
            else lblDiferencia.Foreground = Brushes.Orange; // Sobrante
        }

        private void btnFinalizarCierre_Click(object sender, RoutedEventArgs e)
        {
            MessageBoxResult res = MessageBox.Show("¿Estás seguro de finalizar el turno? Se guardará el reporte de cierre.", "Confirmar", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (res == MessageBoxResult.Yes)
            {
                try
                {
                    using (SqlConnection con = Conexion.ObtenerConexion())
                    {
                        con.Open();
                        string query = @"INSERT INTO CierresCaja (Usuario, FondoInicial, VentasEfectivo, VentasTarjeta, VentasTransferencia, TotalITBIS, TotalVentas, MontoContado, Diferencia, Observaciones) 
                                         VALUES (@usu, @fon, @vef, @vta, @vtr, @itb, @tot, @mon, @dif, @obs)";

                        SqlCommand cmd = new SqlCommand(query, con);
                        cmd.Parameters.AddWithValue("@usu", "Cajero Actual"); // Aquí podrías usar la variable de sesión
                        cmd.Parameters.AddWithValue("@fon", Convert.ToDecimal(txtFondoInicial.Text));
                        cmd.Parameters.AddWithValue("@vef", sEfectivo);
                        cmd.Parameters.AddWithValue("@vta", sTarjeta);
                        cmd.Parameters.AddWithValue("@vtr", sTransfer);
                        cmd.Parameters.AddWithValue("@itb", sITBIS);
                        cmd.Parameters.AddWithValue("@tot", sTotal);
                        cmd.Parameters.AddWithValue("@mon", Convert.ToDecimal(txtMontoContado.Text));

                        decimal.TryParse(txtFondoInicial.Text, out decimal f);
                        decimal.TryParse(txtMontoContado.Text, out decimal m);
                        cmd.Parameters.AddWithValue("@dif", m - (f + sEfectivo));
                        cmd.Parameters.AddWithValue("@obs", txtObs.Text);

                        cmd.ExecuteNonQuery();
                        MessageBox.Show("¡Cierre de caja guardado con éxito!", "Éxito");
                        this.Close();
                    }
                }
                catch (Exception ex) { MessageBox.Show("Error al guardar cierre: " + ex.Message); }
            }
        }
    }
}