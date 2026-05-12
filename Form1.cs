using Guna.UI2.WinForms;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Media;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.StartPanel;




namespace ClientManagement
{
    public partial class Form1 : Form
    {
        private int lastPlayedTabIndex = -1;
        private SoundPlayer currentPlayer = null; 
        private string currentUserName;
        SoundPlayer player;
        static string connectionstring = "Data Source=DESKTOP-0VHPSO2;Initial Catalog=ClientManagement;Integrated Security=True;Trust Server Certificate=True;";


        // Constructor for Form1, initializes components, sets username, loads data, and starts background music and timer
        public Form1(string userName)
        {
            InitializeComponent();
            currentUserName = userName; // takes username from database when logging in for greeting message
            LoadAllData();
            player = new SoundPlayer("background.wav");
            player.PlayLooping();
            timer1.Interval = 1000;
            timer1.Tick += timer1_Tick;
            timer1.Start();
            dataGridView3.CellClick += dataGridView3_CellClick;
            TabControl.SelectedIndexChanged += TabControl1_SelectedIndexChanged;


        }

        private void TabControl1_SelectedIndexChanged(object sender, EventArgs e)
        {
            int currentIndex = TabControl.SelectedIndex;

            if (currentIndex != lastPlayedTabIndex)
            {
                // Stop the current sound if it's playing
                if (currentPlayer != null)
                {
                    currentPlayer.Stop(); // Stop any sound that is playing
                }

                // Play sound based on the selected tab
                switch (currentIndex)
                {
                    case 0:
                        PlaySoundOnce("Client.wav");
                        break;
                    case 1:
                        PlaySoundOnce("Booking.wav");
                        break;
                    case 2:
                        PlaySoundOnce("Workspace.wav");
                        break;
                    case 3:
                        PlaySoundOnce("Supplier.wav");
                        break;
                    default:
                        break;
                }

                lastPlayedTabIndex = currentIndex;
            }
        }

        private void PlaySoundOnce(string soundFile)
        {
            try
            {
                if (currentPlayer != null)
                {
                    currentPlayer.Stop(); // Stop any previously playing sound
                }

                // Create a new sound player for the new sound file
                currentPlayer = new SoundPlayer(soundFile);

                // Play the new sound asynchronously in the background
                Task.Run(() =>
                {
                    currentPlayer.Play(); // Play the sound asynchronously
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error while playing sound: " + ex.Message);
            }
        }



      


        // Updates DateTimePickers to reflect current time every second
        private void timer1_Tick(object sender, EventArgs e)
        {
            guna2DateTimePicker1.Value = DateTime.Now;
            guna2DateTimePicker2.Value = DateTime.Now;
        }

        // Unified method to handle database connections
        private SqlConnection GetConnection()
        {
            var conn = new SqlConnection(connectionstring);
            conn.Open();
            return conn;
        }

        // Unified error handling
        private void ShowError(string message)
        {
            MessageBox.Show(message, "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        // Unified success message
        private void ShowSuccess(string message)
        {
            MessageBox.Show(message, "نجاح", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        // Unified warning message
        private void ShowWarning(string message)
        {
            MessageBox.Show(message, "تحذير", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        // Unified data loading for DataGridViews
        private void LoadDataGridView(DataGridView gridView, string query)
        {
            try
            {
                using (var conn = GetConnection())
                {
                    SqlDataAdapter adapter = new SqlDataAdapter(query, conn);
                    DataTable dt = new DataTable();
                    adapter.Fill(dt);
                    gridView.DataSource = dt;
                }
            }
            catch (Exception ex)
            {
                ShowError("خطأ في تحميل البيانات: " + ex.Message);
            }
        }

        // Loads all data for clients, bookings, and workspaces
        private void LoadAllData()
        {
            greetingLabel.Text = $"مرحبًا بك، {currentUserName}";
            LoadDataGridView(dataGridView1, "SELECT ClientID, Name, Phone, Email FROM Clients ORDER BY ClientID ASC");
            LoadDataGridView(dataGridView2, "SELECT BookingID, ClientID, WorkspaceID, StartTime, EndTime, Price FROM Bookings ORDER BY BookingID ASC");
            LoadDataGridView(dataGridView3, "SELECT WorkspaceID, Status, Type, Price FROM Workspaces ORDER BY WorkspaceID");
            LoadDataGridView(dataGridView4, "SELECT * FROM Suppliers ORDER BY SupplierID");
        }

        // Validates email format
        private bool IsValidEmail(string email)
        {
            try
            {
                var addr = new MailAddress(email);
                return addr.Address == email;
            }
            catch
            {
                return false;
            }
        }

        /////////////////// Start Client management section ///////////////////

        // Handles adding a new client to the database
        private void add_client_Click_2(object sender, EventArgs e)
        {
            string Name = name.Text.Trim();
            string Phone = phone.Text.Trim();
            string Email = email.Text.Trim();

            if (string.IsNullOrEmpty(Name) || string.IsNullOrEmpty(Phone) || string.IsNullOrEmpty(Email))
            {
                ShowWarning("يرجى ملء جميع الحقول!");
                return;
            }
            if (!IsValidEmail(Email))
            {
                ShowError("صيغة البريد الإلكتروني غير صالحة!");
                return;
            }

            try
            {
                using (var conn = GetConnection())
                {
                    // Check for duplicate email or phone
                    string checkQuery = "SELECT COUNT(*) FROM Clients WHERE Email = @Email OR Phone = @Phone";
                    using (var checkCmd = new SqlCommand(checkQuery, conn))
                    {
                        checkCmd.Parameters.AddWithValue("@Email", Email);
                        checkCmd.Parameters.AddWithValue("@Phone", Phone);
                        int count = (int)checkCmd.ExecuteScalar();
                        if (count > 0)
                        {
                            ShowWarning("البريد الإلكتروني أو الهاتف مسجل مسبقًا!");
                            return;
                        }
                    }

                    // Insert new client
                    string query = "INSERT INTO Clients (Name, Phone, Email) VALUES (@Name, @Phone, @Email)";
                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Name", Name);
                        cmd.Parameters.AddWithValue("@Phone", Phone);
                        cmd.Parameters.AddWithValue("@Email", Email);
                        cmd.ExecuteNonQuery();
                    }

                    ShowSuccess("تم إضافة العميل بنجاح!");
                    LoadAllData();
                    name.Text = "";
                    phone.Text = "";
                    email.Text = "";
                }
            }
            catch (Exception ex)
            {
                ShowError("خطأ أثناء إضافة العميل: " + ex.Message);
            }
        }

        // Calls LoadAllData when the form is loaded
        private void Form1_Load(object sender, EventArgs e)
        {
            LoadAllData();
        }

        // Deletes all client records from the database after confirmation
        private void Clear_Data_Click_2(object sender, EventArgs e)
        {
            DialogResult result = MessageBox.Show(
                "هل أنت متأكد أنك تريد حذف جميع سجلات العملاء؟ لا يمكن التراجع عن هذا الإجراء.",
                "تأكيد الحذف",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning
            );
            if (result == DialogResult.Yes)
            {
                try
                {
                    using (var conn = GetConnection())
                    {
                        // Check if there are any bookings associated with clients
                        string checkBookingsQuery = "SELECT COUNT(*) FROM Bookings WHERE ClientID IN (SELECT ClientID FROM Clients)";
                        using (var checkCmd = new SqlCommand(checkBookingsQuery, conn))
                        {
                            int bookingCount = (int)checkCmd.ExecuteScalar();
                            if (bookingCount > 0)
                            {
                                ShowWarning("لا يمكن حذف العملاء لوجود حجوزات مرتبطة!");
                                return;
                            }
                        }

                        // Delete all records from Clients table
                        string deleteQuery = "DELETE FROM Clients";
                        using (var cmd = new SqlCommand(deleteQuery, conn))
                        {
                            cmd.ExecuteNonQuery();
                        }

                        // Reset the identity counter for Clients table
                        string reseedQuery = "DBCC CHECKIDENT ('Clients', RESEED, 0)";
                        using (var cmd = new SqlCommand(reseedQuery, conn))
                        {
                            cmd.ExecuteNonQuery();
                        }

                        ShowSuccess("تم حذف جميع سجلات العملاء بنجاح.");
                        LoadAllData();
                    }
                }
                catch (Exception ex)
                {
                    ShowError("خطأ أثناء حذف السجلات: " + ex.Message);
                }
            }
        }

        // Deletes a selected client from the database
        private void delete_client_Click_2(object sender, EventArgs e)
        {
            if (dataGridView1.SelectedRows.Count > 0)
            {
                string clientId = dataGridView1.SelectedRows[0].Cells["ClientID"].Value.ToString();
                DialogResult result = MessageBox.Show(
                    "هل أنت متأكد أنك تريد حذف هذا العميل؟",
                    "تأكيد الحذف",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning
                );

                if (result == DialogResult.Yes)
                {
                    try
                    {
                        using (var conn = GetConnection())
                        {
                            string query = "DELETE FROM Clients WHERE ClientID = @ClientID";
                            SqlCommand cmd = new SqlCommand(query, conn);
                            {
                                cmd.Parameters.AddWithValue("@ClientID", clientId);
                                int rowsAffected = cmd.ExecuteNonQuery();
                                if (rowsAffected > 0)
                                    ShowSuccess("تم حذف العميل بنجاح!");
                                else
                                    ShowError("لم يتم العثور على العميل!");
                            }
                            LoadAllData();
                        }
                    }
                    catch (Exception ex)
                    {
                        ShowError("خطأ أثناء الحذف: " + ex.Message);
                    }
                }
            }
            else
            {
                ShowWarning("يرجى تحديد عميل لحذفه.");
            }
        }

        /////////////////// End of Client management section ///////////////////

        /////////////////// Start Booking management section ///////////////////

        // Checks if a booking overlaps with existing bookings for a workspace
        private bool IsBookingOverlapping(int workspaceId, DateTime startTime, DateTime endTime)
        {
            try
            {
                using (var conn = GetConnection())
                {
                    string query = @"
                        SELECT COUNT(*) FROM Bookings 
                        WHERE WorkspaceID = @WorkspaceID 
                        AND (StartTime < @EndTime AND EndTime > @StartTime)";
                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@WorkspaceID", workspaceId);
                        cmd.Parameters.AddWithValue("@StartTime", startTime);
                        cmd.Parameters.AddWithValue("@EndTime", endTime);
                        int count = (int)cmd.ExecuteScalar();
                        return count > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError("خطأ أثناء التحقق من الحجز: " + ex.Message);
                return false;
            }
        }

        // Verifies if a client exists in the database
        private bool DoesClientExist(int clientId)
        {
            try
            {
                using (var conn = GetConnection())
                {
                    string query = "SELECT COUNT(*) FROM Clients WHERE ClientID = @ClientID";
                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@ClientID", clientId);
                        int count = (int)cmd.ExecuteScalar();
                        return count > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError("خطأ أثناء التحقق من العميل: " + ex.Message);
                return false;
            }
        }

        // Verifies if a workspace exists in the database
        private bool DoesWorkspaceExist(int workspaceId)
        {
            try
            {
                using (var conn = GetConnection())
                {
                    string query = "SELECT COUNT(*) FROM Workspaces WHERE WorkspaceID = @WorkspaceID";
                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@WorkspaceID", workspaceId);
                        int count = (int)cmd.ExecuteScalar();
                        return count > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError("خطأ أثناء التحقق من المساحة: " + ex.Message);
                return false;
            }
        }

        // Handles booking a workspace for a client
        private void Book_Now_Click(object sender, EventArgs e)
        {
            try
            {
                if (!int.TryParse(CL_ID.Text.Trim(), out int clientId) || !int.TryParse(WS_ID.Text.Trim(), out int workspaceId))
                {
                    ShowWarning("يرجى إدخال أرقام صحيحة لمعرف العميل ومعرف المساحة.");
                    return;
                }

                DateTime startTime = guna2DateTimePicker1.Value;
                double numberOfHours = (double)guna2NumericUpDown1.Value;

                if (numberOfHours <= 0)
                {
                    ShowWarning("يجب اختيار عدد ساعات أكبر من صفر.");
                    return;
                }

                DateTime endTime = startTime.AddHours(numberOfHours);

                if (startTime >= endTime)
                {
                    ShowWarning("وقت البدء يجب أن يكون قبل وقت الانتهاء!");
                    return;
                }

                if (!DoesClientExist(clientId))
                {
                    ShowError("معرف العميل غير موجود. يرجى التحقق من الرقم.");
                    return;
                }

                if (!DoesWorkspaceExist(workspaceId))
                {
                    ShowError("معرف المساحة غير موجود. يرجى التحقق من الرقم.");
                    return;
                }

                if (IsBookingOverlapping(workspaceId, startTime, endTime))
                {
                    ShowWarning("المساحة محجوزة بالفعل في هذا الوقت. يرجى اختيار وقت آخر.");
                    return;
                }

                if (!decimal.TryParse(newPrice.Text.Trim(), out decimal hourlyRate) || hourlyRate <= 0)
                {
                    ShowWarning("يرجى إدخال سعر صحيح وأكبر من صفر.");
                    return;
                }

                decimal totalPrice = (decimal)numberOfHours * hourlyRate;

                using (var conn = GetConnection())
                {
                    string bookingQuery = @"INSERT INTO Bookings (ClientID, WorkspaceID, StartTime, EndTime, Price)
                                           VALUES (@ClientID, @WorkspaceID, @StartTime, @EndTime, @Price)";
                    using (var cmd = new SqlCommand(bookingQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@ClientID", clientId);
                        cmd.Parameters.AddWithValue("@WorkspaceID", workspaceId);
                        cmd.Parameters.AddWithValue("@StartTime", startTime);
                        cmd.Parameters.AddWithValue("@EndTime", endTime);
                        cmd.Parameters.AddWithValue("@Price", totalPrice);
                        cmd.ExecuteNonQuery();
                    }

                    string wsQuery = "UPDATE Workspaces SET Price = @Price WHERE WorkspaceID = @WorkspaceID";
                    using (var cmd = new SqlCommand(wsQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@WorkspaceID", workspaceId);
                        cmd.Parameters.AddWithValue("@Price", hourlyRate);
                        cmd.ExecuteNonQuery();
                    }

                    ShowSuccess($"تم تأكيد الحجز! المبلغ الإجمالي: {totalPrice:F2} جنيه");
                    LoadAllData();
                }
            }
            catch (Exception ex)
            {
                ShowError("خطأ أثناء تأكيد الحجز: " + ex.Message);
            }
        }

        // Checks for expired bookings, notifies the user, and deletes them   =>(many lines I dont understand)
        private void Timer_Tick(object sender, EventArgs e)
        {
            try
            {
                using (var conn = GetConnection())
                {
                    string query = "SELECT BookingID, ClientID, EndTime FROM Bookings WHERE EndTime <= GETDATE()";
                    using (var cmd = new SqlCommand(query, conn))
                    {
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                int bookingId = reader.GetInt32(0);
                                int clientId = reader.GetInt32(1);
                                DateTime endTime = reader.GetDateTime(2);

                                // هنا بنعرض التنبيه للمستخدم
                                Invoke((MethodInvoker)(() =>
                                {
                                    MessageBox.Show($"انتهى حجز العميل رقم {clientId} في {endTime}", "تنبيه الحجز", MessageBoxButtons.OK, MessageBoxIcon.Information);
                                }));

                                // حذف الحجز من قاعدة البيانات
                                using (var deleteConn = GetConnection())
                                {
                                    string deleteQuery = "DELETE FROM Bookings WHERE BookingID = @ID";
                                    using (var deleteCmd = new SqlCommand(deleteQuery, deleteConn))
                                    {
                                        deleteCmd.Parameters.AddWithValue("@ID", bookingId);
                                        deleteCmd.ExecuteNonQuery();
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Invoke((MethodInvoker)(() =>
                {
                    ShowError("خطأ أثناء التحقق من الحجوزات المنتهية: " + ex.Message);
                }));
            }

            // تحديث البيانات بعد المعالجة
            LoadAllData();
        }


        // Refresh bookings data grid view
        private void Refresh_Click(object sender, EventArgs e)
        {
            LoadAllData();
            ShowSuccess("تم تحديث بيانات الحجوزات بنجاح");
        }

        // Deletes all booking records from the database after confirmation
        private void Clear_Bookings_Click(object sender, EventArgs e)
        {
            DialogResult result = MessageBox.Show(
                "هل أنت متأكد أنك تريد حذف جميع سجلات الحجوزات؟ لا يمكن التراجع عن هذا الإجراء.",
                "تأكيد الحذف",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning
            );

            if (result == DialogResult.Yes)
            {
                try
                {
                    using (var conn = GetConnection())
                    {
                        // Delete all records from Bookings table
                        string deleteQuery = "DELETE FROM Bookings";
                        using (var cmd = new SqlCommand(deleteQuery, conn))
                        {
                            cmd.ExecuteNonQuery();
                        }

                        // Reset the identity counter for Bookings table
                        string reseedQuery = "DBCC CHECKIDENT ('Bookings', RESEED, 0)";
                        using (var cmd = new SqlCommand(reseedQuery, conn))
                        {
                            cmd.ExecuteNonQuery();
                        }

                        ShowSuccess("تم حذف جميع سجلات الحجوزات بنجاح.");
                        LoadAllData();
                    }
                }
                catch (Exception ex)
                {
                    ShowError("خطأ أثناء حذف الحجوزات: " + ex.Message);
                }
            }
        }

        // Cancels all bookings for a specific client
        private void Cancel_Bookings_Click(object sender, EventArgs e)
        {
            if (!int.TryParse(CL_ID.Text.Trim(), out int clientId))
            {
                ShowWarning("يرجى إدخال معرف عميل صحيح.");
                return;
            }

            try
            {
                using (var conn = GetConnection())
                {
                    string query = "DELETE FROM Bookings WHERE ClientID = @ClientID";
                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@ClientID", clientId);
                        int rowsAffected = cmd.ExecuteNonQuery();
                        if (rowsAffected > 0)
                            ShowSuccess("تم إلغاء الحجز بنجاح!");
                        else
                            ShowError("لم يتم العثور على حجز لهذا العميل!");
                    }
                    LoadAllData();
                }
            }
            catch (Exception ex)
            {
                ShowError("خطأ أثناء إلغاء الحجز: " + ex.Message);
            }
        }

        /////////////////// End of Booking Management section ///////////////////


        /////////////////// Start of Work Space management section ///////////////////

        // Refresh Work space table in data grid view
        private void Refresh_WS_Click_1(object sender, EventArgs e)
        {
            LoadAllData();
            ShowSuccess("تم تحديث بيانات المساحات بنجاح");
        }

        private void add_ws_Click(object sender, EventArgs e)
        {
            string status = sts.Text.Trim();
            string type = typ.Text.Trim();
            string priceText = price.Text.Trim();

            if (string.IsNullOrEmpty(status) || string.IsNullOrEmpty(type) || string.IsNullOrEmpty(priceText))
            {
                ShowWarning("يرجى ملء جميع الحقول.");
                return;
            }

            if (!decimal.TryParse(priceText, out decimal Price) || Price <= 0)
            {
                ShowError("يرجى إدخال سعر صحيح وأكبر من صفر.");
                return;
            }

            // Ensure an image is selected
            if (pictureBox3.Image == null)
            {
                ShowWarning("يرجى اختيار صورة لمساحة العمل.");
                return;
            }

            try
            {
                // Convert image to byte array
                byte[] imageBytes;
                using (MemoryStream ms = new MemoryStream())
                {
                    pictureBox3.Image.Save(ms, pictureBox3.Image.RawFormat);
                    imageBytes = ms.ToArray();
                }

                using (var conn = GetConnection())
                {
                    string query = "INSERT INTO Workspaces (Status, Type, Price, Workspace_Image) VALUES (@Status, @Type, @Price, @Image)";
                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Status", status);
                        cmd.Parameters.AddWithValue("@Type", type);
                        cmd.Parameters.AddWithValue("@Price", Price);
                        cmd.Parameters.AddWithValue("@Image", imageBytes);

                        cmd.ExecuteNonQuery();
                    }
                    ShowSuccess("تم إضافة مساحة عمل جديدة بنجاح");
                    LoadAllData();
                }
            }
            catch (Exception ex)
            {
                ShowError("خطأ أثناء إضافة مساحة عمل: " + ex.Message);
            }
        }

        // Deletes all workspace records from the database after confirmation
        private void Clear_ws_Data_Click(object sender, EventArgs e)
        {
            DialogResult result = MessageBox.Show(
                "هل أنت متأكد أنك تريد حذف جميع المساحات؟ لا يمكن التراجع عن هذا الإجراء.",
                "تأكيد الحذف",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning
            );

            if (result == DialogResult.Yes)
            {
                try
                {
                    using (var conn = GetConnection())
                    {
                        // Check if there are any bookings associated with workspaces
                        string checkBookingsQuery = "SELECT COUNT(*) FROM Bookings WHERE WorkspaceID IN (SELECT WorkspaceID FROM Workspaces)";
                        using (var checkCmd = new SqlCommand(checkBookingsQuery, conn))
                        {
                            int bookingCount = (int)checkCmd.ExecuteScalar();
                            if (bookingCount > 0)
                            {
                                ShowWarning("لا يمكن حذف المساحات لوجود حجوزات مرتبطة!");
                                return;
                            }
                        }

                        // Delete all records from Workspaces table
                        string deleteQuery = "DELETE FROM Workspaces";
                        using (var cmd = new SqlCommand(deleteQuery, conn))
                        {
                            cmd.ExecuteNonQuery();
                        }

                        // Reset the identity counter for Workspaces table
                        string reseedQuery = "DBCC CHECKIDENT ('Workspaces', RESEED, 0)";
                        using (var cmd = new SqlCommand(reseedQuery, conn))
                        {
                            cmd.ExecuteNonQuery();
                        }

                        ShowSuccess("تم حذف جميع المساحات بنجاح.");
                        LoadAllData();
                    }
                }
                catch (Exception ex)
                {
                    ShowError("خطأ أثناء حذف المساحات: " + ex.Message);
                }
            }
        }

        // Deletes a selected workspace from the database
        private void delete_ws_Click(object sender, EventArgs e)
        {
            if (dataGridView3.SelectedRows.Count == 0)
            {
                ShowWarning("من فضلك اختر المساحة التي تريد حذفها.");
                return;
            }

            int workspaceId = Convert.ToInt32(dataGridView3.SelectedRows[0].Cells["WorkspaceID"].Value);

            try
            {
                using (var conn = GetConnection())
                {
                    string checkBookingQuery = "SELECT COUNT(*) FROM Bookings WHERE WorkspaceID = @WorkspaceID";
                    using (var checkCmd = new SqlCommand(checkBookingQuery, conn))
                    {
                        checkCmd.Parameters.AddWithValue("@WorkspaceID", workspaceId);
                        int bookingCount = (int)checkCmd.ExecuteScalar();
                        if (bookingCount > 0)
                        {
                            ShowWarning("لا يمكن حذف هذه المساحة لأنها محجوزة.");
                            return;
                        }
                    }

                    string deleteQuery = "DELETE FROM Workspaces WHERE WorkspaceID = @WorkspaceID";
                    using (var deleteCmd = new SqlCommand(deleteQuery, conn))
                    {
                        deleteCmd.Parameters.AddWithValue("@WorkspaceID", workspaceId);
                        deleteCmd.ExecuteNonQuery();
                    }

                    ShowSuccess("تم حذف المساحة بنجاح.");
                    LoadAllData();
                }
            }
            catch (Exception ex)
            {
                ShowError("حدث خطأ أثناء الحذف: " + ex.Message);
            }
        }

        // Toggles the status of selected workspaces between Active and Inactive
        private void Modify_ws_Status_Click(object sender, EventArgs e)
        {
            if (dataGridView3.SelectedRows.Count == 0)
            {
                ShowWarning("من فضلك اختر صفاً واحداً على الأقل.");
                return;
            }

            try
            {
                using (var conn = GetConnection())
                {
                    foreach (DataGridViewRow row in dataGridView3.SelectedRows)
                    {
                        int workspaceId = Convert.ToInt32(row.Cells["WorkspaceID"].Value);
                        string currentStatus = row.Cells["Status"].Value.ToString();
                        string newStatus = (currentStatus.ToLower() == "active") ? "Inactive" : "Active";

                        string query = "UPDATE Workspaces SET Status = @NewStatus WHERE WorkspaceID = @ID";
                        using (var cmd = new SqlCommand(query, conn))
                        {
                            cmd.Parameters.AddWithValue("@NewStatus", newStatus);
                            cmd.Parameters.AddWithValue("@ID", workspaceId);
                            cmd.ExecuteNonQuery();
                        }
                    }

                    ShowSuccess("تم تحديث الحالات للصفوف المحددة.");
                    LoadAllData();
                }
            }
            catch (Exception ex)
            {
                ShowError("حدث خطأ أثناء التعديل: " + ex.Message);
            }
        }
        // for choose pic of workspace
        private void Browse_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Title = "اختر صورة لمساحة العمل";
                ofd.Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp";

                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    pictureBox3.Image = Image.FromFile(ofd.FileName);
                }
            }
        }
        //when click on workspace in data grid view
        private void dataGridView3_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            try
            {
                if (e.RowIndex >= 0)
                {
                    // التأكد من أن الخلية تحتوي على قيمة صالحة
                    var cellValue = dataGridView3.Rows[e.RowIndex].Cells["WorkspaceID"].Value;
                    if (cellValue != null && int.TryParse(cellValue.ToString(), out int workspaceId))
                    {
                        LoadWorkspaceImage(workspaceId);
                    }
                    else
                    {
                        ShowError("لا يمكن تحديد مساحة العمل. الرجاء التأكد من تحديد خلية صالحة.");
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError("خطأ أثناء تحديد مساحة العمل: " + ex.Message);
            }
        }

        // دالة لتحميل الصورة من قاعدة البيانات:
        private void LoadWorkspaceImage(int workspaceId)
        {
            try
            {
                using (SqlConnection conn = GetConnection())
                {
                    string query = "SELECT Workspace_Image FROM Workspaces WHERE WorkspaceID = @WorkspaceID";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@WorkspaceID", workspaceId);
                        object result = cmd.ExecuteScalar();

                        if (result != DBNull.Value && result != null)
                        {
                            byte[] imageBytes = (byte[])result;
                            using (MemoryStream ms = new MemoryStream(imageBytes))
                            {
                                pictureBox3.Image = Image.FromStream(ms);
                            }
                        }
                        else
                        {
                            pictureBox3.Image = null;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError("خطأ أثناء تحميل الصورة: " + ex.Message);
            }
        }




        /////////////////// End of work space management section ///////////////////



        /////////////////// Start of suppliers section ///////////////////



        private void add_supplier_Click(object sender, EventArgs e)
        {
            string Name = sup_name.Text.Trim();
            string Phone = sup_phone.Text.Trim();
            string Type = comboBoxType.Text;
            bool IsFreelancer = radioFreelance.Checked;
            bool IsCompany = radioCompany.Checked;
            int NoProducts = (int)numericUpDownProducts.Value;

            // Validation
            if (string.IsNullOrWhiteSpace(Name) ||
                string.IsNullOrWhiteSpace(Phone) ||
                string.IsNullOrWhiteSpace(Type) ||
                (!IsFreelancer && !IsCompany))
            {
                ShowError("يرجى ملء جميع الحقول المطلوبة وتحديد نوع المورد (مستقل أو شركة).");
                return;
            }

            try
            {
                using (var conn = GetConnection())
                {
                    string query = "INSERT INTO Suppliers (Type, Name, Phone, NoProducts, IsFreelancer, IsCompany) " +
                                   "VALUES (@Type, @Name, @Phone, @NoProducts, @IsFreelancer, @IsCompany)";

                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Type", Type);
                        cmd.Parameters.AddWithValue("@Name", Name);
                        cmd.Parameters.AddWithValue("@Phone", Phone);
                        cmd.Parameters.AddWithValue("@NoProducts", NoProducts);
                        cmd.Parameters.AddWithValue("@IsFreelancer", IsFreelancer);
                        cmd.Parameters.AddWithValue("@IsCompany", IsCompany);

                        cmd.ExecuteNonQuery();
                    }

                    ShowSuccess("تم إضافة مورد بنجاح!");
                    LoadAllData();

                
                    sup_name.Text = "";
                    sup_phone.Text = "";
                    comboBoxType.SelectedIndex = -1;
                    radioFreelance.Checked = false;
                    radioCompany.Checked = false;
                    numericUpDownProducts.Value = 0;
                }
            }
            catch
            {
                ShowError("حدث خطأ أثناء إضافة المورد.");
            }
        }


        private void delete_supplier_Click(object sender, EventArgs e)
        {
            if (dataGridView4.SelectedRows.Count > 0)
            {
                string SupplierID = dataGridView4.SelectedRows[0].Cells["SupplierID"].Value.ToString();
                DialogResult result = MessageBox.Show(
                    "هل أنت متأكد أنك تريد حذف هذا المورد؟",
                    "تأكيد الحذف",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning
                );

                if (result == DialogResult.Yes)
                {
                    try
                    {
                        using (var conn = GetConnection())
                        {
                            string query = "DELETE FROM Suppliers WHERE SupplierID = @SupplierID";
                            SqlCommand cmd = new SqlCommand(query, conn);
                            {
                                cmd.Parameters.AddWithValue("@SupplierID", SupplierID);
                                int rowsAffected = cmd.ExecuteNonQuery();
                                if (rowsAffected > 0)
                                    ShowSuccess("تم حذف المورد بنجاح!");
                                else
                                    ShowError("لم يتم العثور على المورد!");
                            }
                            LoadAllData();
                        }
                    }
                    catch (Exception ex)
                    {
                        ShowError("خطأ أثناء الحذف: " + ex.Message);
                    }
                }
            }
            else
            {
                ShowWarning("يرجى تحديد مورد لحذفه.");
            }
        }

        private void refresh_supplier_Click(object sender, EventArgs e)
        {
            LoadAllData();
            ShowSuccess("تم تحديث بيانات الحجوزات بنجاح");
        }



        private void search_supplier_Click(object sender, EventArgs e)
        {
            string Name = sup_name.Text.Trim();
            string Phone = sup_phone.Text.Trim();

            if (string.IsNullOrWhiteSpace(Name) && string.IsNullOrWhiteSpace(Phone))
            {
                ShowWarning("يرجى إدخال اسم أو رقم هاتف للبحث.");
                return;
            }

            try
            {
                using (var conn = GetConnection())
                {
                    string query = "SELECT * FROM Suppliers WHERE 1=1";
                    if (!string.IsNullOrWhiteSpace(Name))
                        query += " AND Name LIKE @Name";
                    if (!string.IsNullOrWhiteSpace(Phone))
                        query += " AND Phone LIKE @Phone";

                    using (SqlDataAdapter adapter = new SqlDataAdapter(query, conn))
                    {
                        if (!string.IsNullOrWhiteSpace(Name))
                            adapter.SelectCommand.Parameters.AddWithValue("@Name", "%" + Name + "%");
                        if (!string.IsNullOrWhiteSpace(Phone))
                            adapter.SelectCommand.Parameters.AddWithValue("@Phone", "%" + Phone + "%");

                        DataTable table = new DataTable();
                        adapter.Fill(table);

                        if (table.Rows.Count == 0)
                        {
                            ShowWarning("لم يتم العثور على موردين مطابقين.");
                            dataGridView4.DataSource = null;
                        }
                        else
                        {
                            dataGridView4.DataSource = table;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError("خطأ أثناء البحث: " + ex.Message);
            }
        }
        //clear all suppliers data
        private void Clear_Sup_Data_Click(object sender, EventArgs e)
        {
            DialogResult result = MessageBox.Show(
                "هل أنت متأكد أنك تريد حذف جميع سجلات الموردين؟ لا يمكن التراجع عن هذا الإجراء.",
                "تأكيد الحذف",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning
            );
            if (result == DialogResult.Yes)
            {
                try
                {
                    using (var conn = GetConnection())
                    {
                       

                        // Delete all records from Clients table
                        string deleteQuery = "DELETE FROM Suppliers";
                        using (var cmd = new SqlCommand(deleteQuery, conn))
                        {
                            cmd.ExecuteNonQuery();
                        }

                        // Reset the identity counter for Clients table
                        string reseedQuery = "DBCC CHECKIDENT ('Suppliers', RESEED, 0)";
                        using (var cmd = new SqlCommand(reseedQuery, conn))
                        {
                            cmd.ExecuteNonQuery();
                        }

                        ShowSuccess("تم حذف جميع سجلات الموردين بنجاح.");
                        LoadAllData();
                    }
                }
                catch (Exception ex)
                {
                    ShowError("خطأ أثناء حذف السجلات: " + ex.Message);
                }
            }
        }


        /////////////////// End of suppliers section ///////////////////





        /////////////////// Start of options section ///////////////////

        // Updates the price for all workspaces
        private void guna2Button8_Click_1(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(newPrice.Text))
            {
                ShowWarning("يرجى إدخال السعر");
                return;
            }

            try
            {
                if (!decimal.TryParse(newPrice.Text.Trim(), out decimal hourlyRate) || hourlyRate <= 0)
                {
                    ShowError("يرجى إدخال سعر صحيح وأكبر من صفر.");
                    return;
                }

                using (var conn = GetConnection())
                {
                    string updateQuery = "UPDATE Workspaces SET Price = @Price";
                    using (var cmd = new SqlCommand(updateQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@Price", hourlyRate);
                        cmd.ExecuteNonQuery();
                    }
                    ShowSuccess("تم تعديل السعر بنجاح");
                    LoadAllData();
                }
            }
            catch (Exception ex)
            {
                ShowError("خطأ أثناء تعديل السعر: " + ex.Message);
            }
        }

        private string HashPassword(string password)
    {
        using (SHA256 sha256 = SHA256.Create())
        {
            byte[] bytes = Encoding.UTF8.GetBytes(password);
            byte[] hash = sha256.ComputeHash(bytes);
            return Convert.ToBase64String(hash);
        }
    }


        //update password
    private void guna2Button1_Click(object sender, EventArgs e)
        {
               string newpass = new_pass.Text;
            if (string.IsNullOrWhiteSpace(newpass))
            {
                MessageBox.Show("Please fill in the password field.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Hash the password
            string hashedPassword = HashPassword(newpass);

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionstring))
                {
                    conn.Open();

                    string query = "UPDATE password SET Password = @Password";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Password", hashedPassword);

                        int rowsAffected = cmd.ExecuteNonQuery();

                        if (rowsAffected > 0)
                        {
                            MessageBox.Show("Password updated successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                        else
                        {
                            MessageBox.Show("No rows updated. Please check the table.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("An error occurred:\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }




        // Toggles background music on or off
        private void audioToggle_CheckedChanged(object sender, EventArgs e)
        {
            if (!audioToggle.Checked)
            {
                player.Stop();
                music_on.Image = Image.FromFile("Mute.png");
            }
            else
            {
                player.PlayLooping();
                music_on.Image = Image.FromFile("Audio.png");
            }
        }

        // Logs out the user and shows the login form
        private void guna2Button14_Click(object sender, EventArgs e)
        {
            var confirmResult = MessageBox.Show("هل تريد تسجيل الخروج بالفعل؟", "تسجيل خروج",
                            MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirmResult == DialogResult.Yes)
            {
                login loginForm = new login();
                loginForm.Show();
                this.Hide();
            }
        }

        // Applies dark mode theme to all controls
        private void ApplyDarkMode(Control.ControlCollection controls)
        {
            foreach (Control ctrl in controls)
            {
                if (ctrl is TabControl tabControl)
                {
                    tabControl.BackColor = Color.FromArgb(45, 45, 45); // Darker base background
                    tabControl.ForeColor = Color.White;
                    foreach (TabPage tab in tabControl.TabPages)
                    {
                        tab.BackColor = Color.FromArgb(60, 60, 60); // Medium dark gray for tabs
                        tab.ForeColor = Color.White;
                        ApplyDarkMode(tab.Controls);
                    }
                }
                else if (ctrl is Guna2GroupBox guna2GroupBox)
                {
                    guna2GroupBox.BackColor = Color.FromArgb(45, 45, 45); // Match tab background
                    guna2GroupBox.ForeColor = Color.White; // Ensure title is readable
                    ApplyDarkMode(guna2GroupBox.Controls); // Apply to child controls
                }
                else
                {
                    ctrl.ForeColor = Color.White;
                    if (!(ctrl is System.Windows.Forms.Button)) // Qualified Button type
                        ctrl.BackColor = Color.FromArgb(60, 60, 60); // Consistent with tab background
                    if (ctrl.HasChildren)
                        ApplyDarkMode(ctrl.Controls);
                }
            }
        }

        private void ApplyLightMode(Control.ControlCollection controls)
        {
            foreach (Control ctrl in controls)
            {
                if (ctrl is TabControl tabControl)
                {
                    tabControl.BackColor = Color.FromArgb(240, 234, 214); // Soft beige
                    tabControl.ForeColor = SystemColors.ControlText;
                    foreach (TabPage tab in tabControl.TabPages)
                    {
                        tab.BackColor = SystemColors.Control; // Light gray
                        tab.ForeColor = SystemColors.ControlText;
                        ApplyLightMode(tab.Controls);
                    }
                }
                else if (ctrl is Guna2GroupBox guna2GroupBox)
                {
                    guna2GroupBox.BackColor = SystemColors.Control; // Light gray
                    guna2GroupBox.ForeColor = SystemColors.ControlText; // Default dark text
                    ApplyLightMode(guna2GroupBox.Controls); // Apply to child controls
                }
                else
                {
                    ctrl.ForeColor = SystemColors.ControlText;
                    ctrl.BackColor = SystemColors.Control;
                    if (ctrl.HasChildren)
                        ApplyLightMode(ctrl.Controls);
                }
            }
        }
        // Toggles between dark and light mode themes
        private void guna2ToggleSwitch1_CheckedChanged(object sender, EventArgs e)
        {
            if (chkDarkMode.Checked)
            {
                this.BackColor = Color.FromArgb(30, 30, 30);
                price_img.Image = Image.FromFile("Price Tag Euro oico.png");
                dark.Image = Image.FromFile("Sun.png");
                dark_mode.Text = "Light mode";
                user.Image = Image.FromFile("User.png");
                num.Image = Image.FromFile("Phone.png");
                mail.Image = Image.FromFile("Email.png");
                ApplyDarkMode(this.Controls);
            }
            else
            {
                this.BackColor = SystemColors.Control;
                price_img.Image = Image.FromFile("Price Tag Euro.png");
                dark.Image = Image.FromFile("Crescent Moon.png");
                dark_mode.Text = "Dark mode";
                user.Image = Image.FromFile("User2.png");
                num.Image = Image.FromFile("Phone2.png");
                mail.Image = Image.FromFile("Mail.png");
                ApplyLightMode(this.Controls);
            }
        }

        /////////////////// End of options section ///////////////////


        // Unified exit method
        private void ExitApplication_Click()
        {
            Application.Exit();
        }

        // Stops background music and exits the application when the form is closing
        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            player?.Stop();
            player?.Dispose();
            Application.Exit();
        }
        private void music_on_Click(object sender, EventArgs e)
        {
        }


        private void dark_Click(object sender, EventArgs e)
        {
        }


        private void label10_Click(object sender, EventArgs e)
        {
        }

        private void label8_Click(object sender, EventArgs e)
        {
        }

        private void label8_Click_1(object sender, EventArgs e)
        {
        }

        private void dark_mode_Click(object sender, EventArgs e)
        {
        }

        private void price_TextChanged(object sender, EventArgs e)
        {
        }

        private void sts_TextChanged(object sender, EventArgs e)
        {
        }

        private void typ_TextChanged(object sender, EventArgs e)
        {
        }

        private void label3_Click_1(object sender, EventArgs e)
        {
        }

        private void label5_Click(object sender, EventArgs e)
        {
        }

        private void label11_Click(object sender, EventArgs e)
        {
        }

        private void label2_Click_1(object sender, EventArgs e)
        {
        }

        private void label4_Click(object sender, EventArgs e)
        {
        }

        private void name_TextChanged_1(object sender, EventArgs e)
        {
        }

        private void mail_Click(object sender, EventArgs e)
        {
        }

        private void num_Click(object sender, EventArgs e)
        {
        }

        private void email_TextChanged_1(object sender, EventArgs e)
        {
        }

        private void groupBox1_Enter(object sender, EventArgs e)
        {
        }


        private void Form1_Load_1(object sender, EventArgs e)
        {
        }

        private void pictureBox4_Click(object sender, EventArgs e)
        {
        }

        private void pictureBox2_Click(object sender, EventArgs e)
        {
        }

        private void email_TextChanged(object sender, EventArgs e)
        {
        }

        private void label3_Click(object sender, EventArgs e)
        {
        }

        private void phone_TextChanged(object sender, EventArgs e)
        {
        }

        private void label2_Click(object sender, EventArgs e)
        {
        }

        private void name_TextChanged(object sender, EventArgs e)
        {
        }

        private void label1_Click(object sender, EventArgs e)
        {
        }

        private void panel1_Paint_1(object sender, PaintEventArgs e)
        {
        }

        private void tabControl1_SelectedIndexChanged(object sender, EventArgs e)
        {
        }

        private void guna2NumericUpDown1_ValueChanged(object sender, EventArgs e)
        {
        }

        private void tabPage4_Click_1(object sender, EventArgs e)
        {
        }

        private void label6_Click(object sender, EventArgs e)
        {
        }

        private void rememberMe_CheckedChanged(object sender, EventArgs e)
        {
        }

        private void guna2Button8_Click(object sender, EventArgs e)
        {
        }

        private void checkBox1_CheckedChanged(object sender, EventArgs e)
        {
        }

        private void audioToggleCheckBox_CheckedChanged(object sender, EventArgs e)
        {
        }

        private void pictureBox7_Click(object sender, EventArgs e)
        {
            ExitApplication_Click();
        }

        private void pictureBox6_Click(object sender, EventArgs e)
        {
            ExitApplication_Click();
        }

        private void pictureBox5_Click(object sender, EventArgs e)
        {
            ExitApplication_Click();
        }

        private void pictureBox1_Click(object sender, EventArgs e)
        {
            ExitApplication_Click();
        }

        private void button3_Click(object sender, EventArgs e)
        {

        }

        private void pictureBox2_Click_1(object sender, EventArgs e)
        {
            ExitApplication_Click();
        }

       

        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

        private void guna2NumericUpDown3_ValueChanged(object sender, EventArgs e)
        {

        }

        private void checkBox1_CheckedChanged_1(object sender, EventArgs e)
        {

        }

        private void guna2TextBox2_TextChanged(object sender, EventArgs e)
        {

        }

        private void label12_Click(object sender, EventArgs e)
        {

        }

        private void guna2GroupBox1_Click(object sender, EventArgs e)
        {

        }

        private void radioFreelance_CheckedChanged(object sender, EventArgs e)
        {

        }
    }

}