using System;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Data.SqlClient;

namespace POS_Inventario
{
    public partial class AgregarClienteCajaWindow : Window
    {
        // Esta variable guardará la cédula para devolverla a la Caja automáticamente
        public string CedulaCreada { get; private set; }

        public AgregarClienteCajaWindow()
        {
            InitializeComponent();
        }

        // Auto-formato del RNC/Cédula
        private void txtCedula_TextChanged(object sender, TextChangedEventArgs e)
        {
            TextBox textBox = sender as TextBox;
            if (textBox == null) return;

            string numeros = Regex.Replace(textBox.Text, "[^0-9]", "");
            string formateado = numeros;

            if (numeros.Length >= 4 && numeros.Length <= 10) formateado = numeros.Insert(3, "-");
            else if (numeros.Length >= 11) formateado = numeros.Insert(3, "-").Insert(11, "-");

            if (textBox.Text != formateado)
            {
                textBox.Text = formateado;
                textBox.SelectionStart = formateado.Length;
            }
        }

        private void btnGuardar_Click(object sender, RoutedEventArgs e)
        {
            string nombre = txtNombre.Text.Trim();
            string cedula = txtCedula.Text.Trim();

            if (string.IsNullOrWhiteSpace(nombre) || cedula.Length < 13)
            {
                MessageBox.Show("El nombre y el RNC/Cédula completo son obligatorios.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (SqlConnection con = Conexion.ObtenerConexion())
                {
                    con.Open();
                    // Verificar si ya existe
                    SqlCommand checkCmd = new SqlCommand("SELECT COUNT(*) FROM Clientes WHERE CedulaRNC = @ced", con);
                    checkCmd.Parameters.AddWithValue("@ced", cedula);

                    if ((int)checkCmd.ExecuteScalar() > 0)
                    {
                        MessageBox.Show("Esa cédula ya está registrada.", "Error");
                        return;
                    }

                    // Insertar
                    string q = "INSERT INTO Clientes (Nombre, CedulaRNC, Telefono) VALUES (@nom, @ced, @tel)";
                    SqlCommand cmd = new SqlCommand(q, con);
                    cmd.Parameters.AddWithValue("@nom", nombre);
                    cmd.Parameters.AddWithValue("@ced", cedula);
                    cmd.Parameters.AddWithValue("@tel", txtTelefono.Text.Trim());
                    cmd.ExecuteNonQuery();

                    // Guardamos la cédula para pasarla a la caja
                    CedulaCreada = cedula;
                    this.DialogResult = true; // Éxito
                    this.Close();
                }
            }
            catch (Exception ex) { MessageBox.Show("Error al guardar: " + ex.Message); }
        }

        private void btnCancelar_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }
    }
}