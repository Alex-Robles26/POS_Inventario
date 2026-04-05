using System;
using System.Data;
using System.Text.RegularExpressions; // Necesario para limpiar el texto
using System.Windows;
using System.Windows.Controls;
using Microsoft.Data.SqlClient;

namespace POS_Inventario
{
    public partial class ClientesWindow : Window
    {
        public ClientesWindow()
        {
            InitializeComponent();
            CargarClientes();
        }

        private void CargarClientes()
        {
            try
            {
                using (SqlConnection con = Conexion.ObtenerConexion())
                {
                    con.Open();
                    string query = "SELECT IdCliente, Nombre, CedulaRNC, Telefono, Puntos FROM Clientes ORDER BY Nombre ASC";
                    SqlDataAdapter da = new SqlDataAdapter(query, con);
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    dgClientes.ItemsSource = dt.DefaultView;
                }
            }
            catch (Exception ex) { MessageBox.Show("Error al cargar: " + ex.Message); }
        }

        // --- LÓGICA PREMIUM: AUTO-FORMATO DE CÉDULA (XXX-XXXXXXX-X) ---
        private void txtCedula_TextChanged(object sender, TextChangedEventArgs e)
        {
            TextBox textBox = sender as TextBox;
            if (textBox == null) return;

            // 1. Quitamos todo lo que no sea un número (letras, guiones viejos, espacios)
            string numeros = Regex.Replace(textBox.Text, "[^0-9]", "");

            string formateado = numeros;

            // 2. Aplicamos la máscara de Cédula Dominicana
            if (numeros.Length >= 4 && numeros.Length <= 10)
            {
                formateado = numeros.Insert(3, "-");
            }
            else if (numeros.Length >= 11)
            {
                formateado = numeros.Insert(3, "-").Insert(11, "-");
            }

            // 3. Actualizamos el TextBox si el texto cambió (para no hacer loops infinitos)
            if (textBox.Text != formateado)
            {
                textBox.Text = formateado;
                textBox.SelectionStart = formateado.Length; // Mandamos el cursor al final
            }
        }

        private void btnGuardar_Click(object sender, RoutedEventArgs e)
        {
            string nombre = txtNombre.Text.Trim();
            string cedula = txtCedula.Text.Trim();

            if (string.IsNullOrWhiteSpace(nombre) || string.IsNullOrWhiteSpace(cedula))
            {
                MessageBox.Show("El Nombre y la Cédula/RNC son obligatorios.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (SqlConnection con = Conexion.ObtenerConexion())
                {
                    con.Open();

                    // Verificamos que no exista otro cliente con esa cédula
                    string checkQuery = "SELECT COUNT(*) FROM Clientes WHERE CedulaRNC = @ced";
                    SqlCommand checkCmd = new SqlCommand(checkQuery, con);
                    checkCmd.Parameters.AddWithValue("@ced", cedula);

                    if ((int)checkCmd.ExecuteScalar() > 0)
                    {
                        MessageBox.Show("Este RNC o Cédula ya está registrado con otro cliente.", "Duplicado", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    // Guardamos el cliente
                    string query = @"INSERT INTO Clientes (Nombre, CedulaRNC, Telefono, Email) 
                                     VALUES (@nom, @ced, @tel, @mail)";

                    SqlCommand cmd = new SqlCommand(query, con);
                    cmd.Parameters.AddWithValue("@nom", nombre);
                    cmd.Parameters.AddWithValue("@ced", cedula);
                    cmd.Parameters.AddWithValue("@tel", txtTelefono.Text.Trim());
                    cmd.Parameters.AddWithValue("@mail", txtEmail.Text.Trim());

                    cmd.ExecuteNonQuery();
                    MessageBox.Show("Cliente registrado exitosamente.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);

                    // Limpiar formulario y refrescar tabla
                    txtNombre.Clear();
                    txtCedula.Clear();
                    txtTelefono.Clear();
                    txtEmail.Clear();

                    CargarClientes();
                }
            }
            catch (Exception ex) { MessageBox.Show("Error de base de datos: " + ex.Message); }
        }
    }
}