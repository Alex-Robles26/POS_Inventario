using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Data.SqlClient;

namespace POS_Inventario
{
    public partial class MainWindow : Window
    {
        // Variable para saber qué producto estamos editando o eliminando
        int idProductoSeleccionado = 0;

        public MainWindow()
        {
            InitializeComponent();
            CargarInventario();
        }

        private void CargarInventario(string busqueda = "")
        {
            try
            {
                using (SqlConnection con = Conexion.ObtenerConexion())
                {
                    con.Open();
                    string query = "SELECT IdProducto, CodigoBarras, Nombre, Precio, Stock, StockMinimo FROM Productos";

                    if (!string.IsNullOrEmpty(busqueda))
                    {
                        query += " WHERE Nombre LIKE @busca OR CodigoBarras LIKE @busca";
                    }

                    query += " ORDER BY Nombre ASC";

                    SqlCommand cmd = new SqlCommand(query, con);
                    if (!string.IsNullOrEmpty(busqueda))
                    {
                        cmd.Parameters.AddWithValue("@busca", "%" + busqueda + "%");
                    }

                    SqlDataAdapter da = new SqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    dgProductos.ItemsSource = dt.DefaultView;
                }
            }
            catch (Exception ex) { MessageBox.Show("Error al cargar inventario: " + ex.Message); }
        }

        private void btnGuardar_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtNombre.Text) || string.IsNullOrWhiteSpace(txtPrecio.Text))
            {
                MessageBox.Show("El nombre y el precio son obligatorios.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (SqlConnection con = Conexion.ObtenerConexion())
                {
                    con.Open();
                    SqlCommand cmd = new SqlCommand();
                    cmd.Connection = con;

                    if (idProductoSeleccionado == 0) // Es un producto nuevo
                    {
                        cmd.CommandText = @"INSERT INTO Productos (CodigoBarras, Nombre, Precio, Stock, StockMinimo) 
                                            VALUES (@cod, @nom, @pre, @stk, @min)";
                    }
                    else // Es una actualización
                    {
                        cmd.CommandText = @"UPDATE Productos SET 
                                            CodigoBarras = @cod, Nombre = @nom, Precio = @pre, Stock = @stk, StockMinimo = @min 
                                            WHERE IdProducto = @id";
                        cmd.Parameters.AddWithValue("@id", idProductoSeleccionado);
                    }

                    cmd.Parameters.AddWithValue("@cod", txtCodigo.Text.Trim());
                    cmd.Parameters.AddWithValue("@nom", txtNombre.Text.Trim());
                    cmd.Parameters.AddWithValue("@pre", Convert.ToDecimal(txtPrecio.Text));
                    cmd.Parameters.AddWithValue("@stk", string.IsNullOrWhiteSpace(txtStock.Text) ? 0 : Convert.ToInt32(txtStock.Text));
                    cmd.Parameters.AddWithValue("@min", string.IsNullOrWhiteSpace(txtStockMinimo.Text) ? 5 : Convert.ToInt32(txtStockMinimo.Text));

                    cmd.ExecuteNonQuery();
                    MessageBox.Show("Producto guardado exitosamente.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);

                    LimpiarFormulario();
                    CargarInventario();
                }
            }
            catch (Exception ex) { MessageBox.Show("Error al guardar: " + ex.Message); }
        }

        // --- LÓGICA PARA SELECCIONAR UN PRODUCTO DE LA TABLA ---
        private void dgProductos_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgProductos.SelectedItem is DataRowView row)
            {
                idProductoSeleccionado = Convert.ToInt32(row["IdProducto"]);
                txtCodigo.Text = row["CodigoBarras"].ToString();
                txtNombre.Text = row["Nombre"].ToString();
                txtPrecio.Text = row["Precio"].ToString();
                txtStock.Text = row["Stock"].ToString();
                txtStockMinimo.Text = row["StockMinimo"].ToString();

                btnGuardar.Content = "Actualizar"; // Cambiamos el texto del botón
            }
        }

        // --- LÓGICA PARA ELIMINAR EL PRODUCTO ---
        private void btnEliminar_Click(object sender, RoutedEventArgs e)
        {
            if (idProductoSeleccionado == 0)
            {
                MessageBox.Show("Por favor, selecciona un producto de la tabla primero.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            MessageBoxResult confirmacion = MessageBox.Show($"¿Estás seguro de que deseas eliminar '{txtNombre.Text}'?\nEsta acción no se puede deshacer.", "Confirmar Eliminación", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (confirmacion == MessageBoxResult.Yes)
            {
                try
                {
                    using (SqlConnection con = Conexion.ObtenerConexion())
                    {
                        con.Open();
                        // Primero verificamos si el producto ya fue vendido alguna vez
                        SqlCommand checkCmd = new SqlCommand("SELECT COUNT(*) FROM DetalleVentas WHERE IdProducto = @id", con);
                        checkCmd.Parameters.AddWithValue("@id", idProductoSeleccionado);
                        int ventasAsociadas = (int)checkCmd.ExecuteScalar();

                        if (ventasAsociadas > 0)
                        {
                            MessageBox.Show("No puedes eliminar este producto porque ya tiene ventas registradas en el historial.\n\nSugerencia: Cambia su stock a 0 si ya no lo vendes.", "No permitido", MessageBoxButton.OK, MessageBoxImage.Error);
                            return;
                        }

                        // Si no tiene ventas, lo eliminamos
                        SqlCommand cmd = new SqlCommand("DELETE FROM Productos WHERE IdProducto = @id", con);
                        cmd.Parameters.AddWithValue("@id", idProductoSeleccionado);
                        cmd.ExecuteNonQuery();

                        MessageBox.Show("Producto eliminado exitosamente.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
                        LimpiarFormulario();
                        CargarInventario();
                    }
                }
                catch (Exception ex) { MessageBox.Show("Error al eliminar: " + ex.Message); }
            }
        }

        private void txtBuscar_TextChanged(object sender, TextChangedEventArgs e)
        {
            CargarInventario(txtBuscar.Text.Trim());
        }

        private void btnLimpiar_Click(object sender, RoutedEventArgs e)
        {
            LimpiarFormulario();
        }

        private void LimpiarFormulario()
        {
            idProductoSeleccionado = 0;
            txtCodigo.Clear();
            txtNombre.Clear();
            txtPrecio.Clear();
            txtStock.Clear();
            txtStockMinimo.Clear();
            btnGuardar.Content = "Guardar";
            dgProductos.SelectedItem = null;
        }
    }
}