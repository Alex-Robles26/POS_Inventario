using System.Collections.Generic;
using System.Windows;
using System.Windows.Input; // Necesario para el MouseButtonEventArgs

namespace POS_Inventario
{
    public partial class SeleccionarProductoWindow : Window
    {
        // Propiedad para devolver el producto elegido a la caja
        public ProductoDTO ProductoSeleccionado { get; set; }

        public SeleccionarProductoWindow(List<ProductoDTO> productos)
        {
            InitializeComponent();
            lstProductos.ItemsSource = productos;
        }

        // --- BOTÓN SELECCIONAR ---
        private void btnSeleccionar_Click(object sender, RoutedEventArgs e)
        {
            if (lstProductos.SelectedItem != null)
            {
                ProductoSeleccionado = (ProductoDTO)lstProductos.SelectedItem;
                this.DialogResult = true; // Cierra la ventana y avisa que hubo éxito
                this.Close();
            }
            else
            {
                MessageBox.Show("Por favor, selecciona un producto de la lista.", "Aviso");
            }
        }

        // --- ACCIÓN DE DOBLE CLIC (La que te daba el error) ---
        private void lstProductos_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            btnSeleccionar_Click(null, null); // Llama a la lógica del botón seleccionar
        }

        // --- BOTÓN CANCELAR ---
        private void btnCancelar_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }
    }

    // Clase auxiliar para transportar los datos del producto
    public class ProductoDTO
    {
        public int IdProducto { get; set; }
        public string Nombre { get; set; }
        public decimal Precio { get; set; }
        public int Stock { get; set; }
        // Lo que se verá en la lista
        public string NombreCompleto => $"{Nombre} - RD$ {Precio:N2} (Stock: {Stock})";
    }
}