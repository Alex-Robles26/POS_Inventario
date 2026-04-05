using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Data.SqlClient;

namespace POS_Inventario
{
    public partial class UsuariosWindow : Window
    {
        public UsuariosWindow()
        {
            InitializeComponent();
            CargarUsuarios(); // Cargamos la tabla apenas se abre la ventana
        }

        private void CargarUsuarios()
        {
            try
            {
                using (SqlConnection con = Conexion.ObtenerConexion())
                {
                    con.Open();
                    // Ocultamos la contraseña en la consulta por seguridad
                    string query = "SELECT IdUsuario AS 'ID', NombreCompleto AS 'Nombre', Usuario AS 'Login', Rol FROM Usuarios";
                    SqlCommand cmd = new SqlCommand(query, con);
                    SqlDataAdapter da = new SqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    dgUsuarios.ItemsSource = dt.DefaultView;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cargar usuarios: " + ex.Message);
            }
        }

        private void btnGuardar_Click(object sender, RoutedEventArgs e)
        {
            string nombre = txtNombre.Text.Trim();
            string usuario = txtUsuario.Text.Trim();
            string contrasena = txtContrasena.Text.Trim();
            string rol = ((ComboBoxItem)cmbRol.SelectedItem).Content.ToString();

            if (string.IsNullOrEmpty(nombre) || string.IsNullOrEmpty(usuario) || string.IsNullOrEmpty(contrasena))
            {
                MessageBox.Show("Por favor llena todos los campos.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (SqlConnection con = Conexion.ObtenerConexion())
                {
                    con.Open();

                    // 1. Verificamos si el usuario ya existe
                    string checkQuery = "SELECT COUNT(*) FROM Usuarios WHERE Usuario = @user";
                    SqlCommand checkCmd = new SqlCommand(checkQuery, con);
                    checkCmd.Parameters.AddWithValue("@user", usuario);
                    int existe = (int)checkCmd.ExecuteScalar();

                    if (existe > 0)
                    {
                        MessageBox.Show("Ese nombre de usuario de Login ya está en uso. Por favor elige otro.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    // 2. Insertamos el nuevo usuario
                    string query = "INSERT INTO Usuarios (NombreCompleto, Usuario, Contrasena, Rol) VALUES (@nombre, @user, @pass, @rol)";
                    SqlCommand cmd = new SqlCommand(query, con);
                    cmd.Parameters.AddWithValue("@nombre", nombre);
                    cmd.Parameters.AddWithValue("@user", usuario);
                    cmd.Parameters.AddWithValue("@pass", contrasena);
                    cmd.Parameters.AddWithValue("@rol", rol);

                    cmd.ExecuteNonQuery();

                    MessageBox.Show("Usuario guardado con éxito.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);

                    // Limpiamos el formulario y recargamos la tabla
                    txtNombre.Clear();
                    txtUsuario.Clear();
                    txtContrasena.Clear();
                    CargarUsuarios();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al guardar el usuario: " + ex.Message, "Error");
            }
        }
    }
}