using System;
using System.Data;
using System.Windows;
using Microsoft.Data.SqlClient;

namespace POS_Inventario
{
    public partial class AgregarProductoWindow : Window
    {
        public AgregarProductoWindow()
        {
            InitializeComponent();
            CargarCategorias();
        }

        private void CargarCategorias()
        {
            try
            {
                using (SqlConnection con = Conexion.ObtenerConexion())
                {
                    con.Open();
                    SqlCommand cmd = new SqlCommand("SELECT IdCategoria, Nombre FROM Categorias", con);
                    SqlDataAdapter da = new SqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    cmbCategoria.ItemsSource = dt.DefaultView;
                    cmbCategoria.DisplayMemberPath = "Nombre";
                    cmbCategoria.SelectedValuePath = "IdCategoria";
                }
            }
            catch (Exception ex) { MessageBox.Show("Error: " + ex.Message); }
        }

        private void btnGuardar_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtNombre.Text) || cmbCategoria.SelectedValue == null ||
                string.IsNullOrWhiteSpace(txtPrecio.Text) || string.IsNullOrWhiteSpace(txtStock.Text) ||
                string.IsNullOrWhiteSpace(txtStockMinimo.Text))
            {
                MessageBox.Show("Llena todos los campos.", "Aviso");
                return;
            }

            try
            {
                using (SqlConnection con = Conexion.ObtenerConexion())
                {
                    con.Open();
                    string query = @"INSERT INTO Productos (CodigoBarras, Nombre, IdCategoria, Precio, Stock, StockMinimo) 
                                     VALUES (@codigo, @nombre, @idCategoria, @precio, @stock, @minimo)";

                    SqlCommand cmd = new SqlCommand(query, con);
                    cmd.Parameters.AddWithValue("@codigo", txtCodigo.Text.Trim());
                    cmd.Parameters.AddWithValue("@nombre", txtNombre.Text.Trim());
                    cmd.Parameters.AddWithValue("@idCategoria", cmbCategoria.SelectedValue);
                    cmd.Parameters.AddWithValue("@precio", Convert.ToDecimal(txtPrecio.Text));
                    cmd.Parameters.AddWithValue("@stock", Convert.ToInt32(txtStock.Text));
                    cmd.Parameters.AddWithValue("@minimo", Convert.ToInt32(txtStockMinimo.Text));

                    cmd.ExecuteNonQuery();
                    MessageBox.Show("Producto guardado.");
                    this.Close();
                }
            }
            catch (Exception ex) { MessageBox.Show("Error: " + ex.Message); }
        }

        private void btnCancelar_Click(object sender, RoutedEventArgs e) => this.Close();
    }
}