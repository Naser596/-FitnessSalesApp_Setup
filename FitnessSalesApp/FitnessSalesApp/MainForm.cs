using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using FitnessSalesApp.Data;
using FitnessSalesApp.Models;
using System.Linq;
using FitnessSalesApp.Services;

namespace FitnessSalesApp
{

    public partial class MainForm : Form
    {
        private readonly DatabaseHelper _dbHelper;
        // Removed _excelService field as method is now static
        private Panel _pnlProducts;
        private Panel _pnlNotes;
        private Panel _pnlActions;
        private TextBox _txtNotes;
        private readonly List<ProductControl> _productControls = new List<ProductControl>();
        private readonly DateTime _currentDate = DateTime.Now;

        // Colors
        private readonly Color _gradientStart = Color.FromArgb(240, 242, 245); // Soft Gray
        private readonly Color _gradientEnd = Color.FromArgb(220, 230, 240);   // Soft Blue-Gray
        private readonly Color _panelColor = Color.White;
        private readonly Color _accentColor = Color.FromArgb(0, 120, 215); // Profesh Blue
        private readonly Color _textColor = Color.FromArgb(45, 45, 48);

        public MainForm()
        {
            InitializeComponent();
            _dbHelper = new DatabaseHelper();
            // Removed _excelService instantiation
            SetupUI();
            LoadData();

            // Enable double buffering for smooth gradient
            this.DoubleBuffered = true;
            this.ResizeRedraw = true;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var brush = new LinearGradientBrush(this.ClientRectangle, _gradientStart, _gradientEnd, 45F))
            {
                e.Graphics.FillRectangle(brush, this.ClientRectangle);
            }
        }

        private void SetupUI()
        {
            this.Text = "Fitness Sales Manager";
            this.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Regular, GraphicsUnit.Point);
            this.Size = new Size(1000, 700);
            this.MinimumSize = new Size(800, 600);

            // Header
            Label lblHeader = new Label
            {
                Text = "Daily Sales Tracker",
                Font = new Font("Segoe UI Semibold", 18F, FontStyle.Bold),
                ForeColor = _textColor,
                AutoSize = true,
                Location = new Point(20, 20),
                BackColor = Color.Transparent
            };
            this.Controls.Add(lblHeader);

            // Date Label
            Label lblDate = new Label
            {
                Text = _currentDate.ToLongDateString(),
                Font = new Font("Segoe UI Semibold", 11F),
                ForeColor = Color.DimGray,
                AutoSize = true,
                Location = new Point(22, 55),
                BackColor = Color.Transparent
            };
            this.Controls.Add(lblDate);

            // Layout constants
            int pnlTop = 100;
            int pnlBottomHeight = 80;
            int gap = 20;

            // Bottom Panel (Actions) - Docked Bottom
            _pnlActions = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = pnlBottomHeight,
                BackColor = Color.Transparent, // Let gradient show or make it semi-transparent
                Padding = new Padding(20)
            };
            this.Controls.Add(_pnlActions);

            // Main Container for Left/Right
            TableLayoutPanel mainLayout = new TableLayoutPanel
            {
                Location = new Point(20, pnlTop),
                Size = new Size(this.ClientSize.Width - 40, this.ClientSize.Height - pnlBottomHeight - pnlTop - gap),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Color.Transparent
            };
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65F)); // Left 65%
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35F)); // Right 35%
            this.Controls.Add(mainLayout);

            // Left Panel (Products)
            _pnlProducts = CreateRoundedPanel();
            _pnlProducts.Dock = DockStyle.Fill;
            _pnlProducts.AutoScroll = true;
            mainLayout.Controls.Add(_pnlProducts, 0, 0);

            Label lblProducts = CreateHeaderLabel("Products", _accentColor);
            _pnlProducts.Controls.Add(lblProducts);

            // Right Panel (Notes)
            _pnlNotes = CreateRoundedPanel();
            _pnlNotes.Dock = DockStyle.Fill;
            mainLayout.Controls.Add(_pnlNotes, 1, 0);

            Label lblNotes = CreateHeaderLabel("Daily Notes", _accentColor);
            _pnlNotes.Controls.Add(lblNotes);

            // Notes TextBox
            _txtNotes = new TextBox
            {
                Multiline = true,
                Location = new Point(15, 50),
                Size = new Size(200, 300), // Height will be adjusted by Anchor
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 10F),
                BackColor = Color.WhiteSmoke
            };
            // Simple placeholder hack if needed, but sticking to request for styling
            _pnlNotes.Controls.Add(_txtNotes);

            // Buttons in Bottom Panel
            Button btnSave = CreateStyledButton("Save Changes", _accentColor);
            btnSave.Location = new Point(this.ClientSize.Width - btnSave.Width - 40, 15);
            btnSave.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnSave.Click += BtnSave_Click;
            _pnlActions.Controls.Add(btnSave);
        }

        private Panel CreateRoundedPanel()
        {
            Panel p = new Panel
            {
                BackColor = _panelColor,
                Padding = new Padding(5)
            };

            p.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = GetRoundedPath(p.ClientRectangle, 20))
                using (var pen = new Pen(Color.LightGray, 1))
                {
                    e.Graphics.DrawPath(pen, path);
                }
            };

            // To actually clip to rounded corner is complex in WinForms panels without custom painting background.
            // For simplicity in a single file, we leave it rectangular but with a nice layout.
            // User requested modern layout, we rely on the clean white look on gradient.
            return p;
        }

        private static GraphicsPath GetRoundedPath(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            float r = radius;
            path.AddArc(rect.X, rect.Y, r, r, 180, 90);
            path.AddArc(rect.Right - r, rect.Y, r, r, 270, 90);
            path.AddArc(rect.Right - r, rect.Bottom - r, r, r, 0, 90);
            path.AddArc(rect.X, rect.Bottom - r, r, r, 90, 90);
            path.CloseFigure();
            return path;
        }

        private static Label CreateHeaderLabel(string text, Color accentColor)
        {
            return new Label
            {
                Text = text,
                Font = new Font("Segoe UI Semibold", 12F),
                ForeColor = accentColor,
                Location = new Point(15, 15),
                AutoSize = true
            };
        }

        private static Button CreateStyledButton(string text, Color baseColor)
        {
            Button btn = new Button
            {
                Text = text,
                Size = new Size(200, 50),
                FlatStyle = FlatStyle.Flat,
                BackColor = baseColor,
                ForeColor = Color.White,
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI Semibold", 11F)
            };
            btn.FlatAppearance.BorderSize = 0;

            btn.MouseEnter += (s, e) => btn.BackColor = ControlPaint.Light(baseColor);
            btn.MouseLeave += (s, e) => btn.BackColor = baseColor;

            // Rounded corners
            btn.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = GetRoundedPath(btn.ClientRectangle, 20))
                {
                    btn.Region = new Region(path);
                }
            };

            return btn;
        }

        private void LoadData()
        {
            // Load Products
            var products = _dbHelper.GetProducts();
            int y = 50;
            foreach (var p in products)
            {
                var pc = new ProductControl(p, y);
                pc.Container.Width = _pnlProducts.Width - 40; // responsive width
                pc.Container.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

                _pnlProducts.Controls.Add(pc.Container);
                _productControls.Add(pc);
                y += 60;
            }

            // Load Notes
            _txtNotes.Text = _dbHelper.GetNoteForDate(_currentDate);
        }

        // Helper class for UI row
        public class ProductControl
        {
            public Product Product { get; }
            public Panel Container { get; }
            private readonly NumericUpDown _nud;
            private readonly CheckBox _chkPaidLater;
            private readonly TextBox _txtClientName;

            public ProductControl(Product p, int y)
            {
                Product = p;
                Container = new Panel
                {
                    Location = new Point(20, y),
                    Size = new Size(580, 50),
                    BackColor = Color.WhiteSmoke
                };

                // Product Name
                Label lblName = new Label
                {
                    Text = p.Name,
                    Font = new Font("Segoe UI Semibold", 10F),
                    Location = new Point(10, 15),
                    AutoSize = true
                };

                // Price Label
                Label lblPrice = new Label
                {
                    Text = $"{p.Price:N0} Den",
                    Font = new Font("Segoe UI", 9F, FontStyle.Italic),
                    ForeColor = Color.DimGray,
                    Location = new Point(150, 15),
                    AutoSize = true
                };

                // Quantity
                _nud = new NumericUpDown
                {
                    Location = new Point(250, 12),
                    Width = 60,
                    Minimum = 0,
                    Maximum = 1000,
                    Font = new Font("Segoe UI", 10F),
                    BorderStyle = BorderStyle.FixedSingle
                };

                // Pay Later Checkbox
                _chkPaidLater = new CheckBox
                {
                    Text = "Pay Later",
                    Location = new Point(320, 12),
                    AutoSize = true,
                    Font = new Font("Segoe UI", 9F)
                };

                // Client Name TextBox (Hidden by default)
                _txtClientName = new TextBox
                {
                    // PlaceholderText = "Client Name", // Not supported in .NET 4.7.2 natively
                    Location = new Point(410, 12),
                    Width = 150,
                    Font = new Font("Segoe UI", 9F),
                    BorderStyle = BorderStyle.FixedSingle,
                    Visible = false
                };

                // Event: Color coding and Visibility
                _chkPaidLater.CheckedChanged += (s, e) =>
                {
                    bool isUnpaid = _chkPaidLater.Checked;
                    lblName.ForeColor = isUnpaid ? Color.Red : Color.Black;
                    _txtClientName.Visible = isUnpaid;
                    if (!isUnpaid) _txtClientName.Text = ""; // Clear if unchecked
                };

                Container.Controls.Add(lblName);
                Container.Controls.Add(lblPrice);
                Container.Controls.Add(_nud);
                Container.Controls.Add(_chkPaidLater);
                Container.Controls.Add(_txtClientName);
            }

            public int Quantity => (int)_nud.Value;
            public bool IsPaidLater => _chkPaidLater.Checked;
            public string ClientName => _txtClientName.Text.Trim();

            public void Reset()
            {
                _nud.Value = 0;
                _chkPaidLater.Checked = false;
                _txtClientName.Text = "";
                _txtClientName.Visible = false;
            }
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            try
            {
                // 1. Gather Data & Validation
                var newSales = new List<Sale>();

                foreach (var pc in _productControls)
                {
                    if (pc.Quantity > 0)
                    {
                        // Validation: If Pay Later, Client Name is required
                        if (pc.IsPaidLater && string.IsNullOrWhiteSpace(pc.ClientName))
                        {
                            MessageBox.Show($"Please enter a Client Name for {pc.Product.Name} (Pay Later).", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return; // Stop save
                        }

                        newSales.Add(new Sale
                        {
                            ProductId = pc.Product.Id,
                            ProductName = pc.Product.Name,
                            Quantity = pc.Quantity,
                            IsPaidLater = pc.IsPaidLater,
                            ClientName = pc.ClientName,
                            Date = _currentDate,
                            TotalPrice = pc.Quantity * pc.Product.Price
                        });
                    }
                }

                if (newSales.Count == 0 && string.IsNullOrWhiteSpace(_txtNotes.Text))
                {
                    MessageBox.Show("No changes to save.", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                // 2. Save NEW data to DB (Append)
                foreach (var sale in newSales)
                {
                    _dbHelper.SaveSale(sale);
                }

                // Save Note (Upsert)
                _dbHelper.SaveNote(_currentDate, _txtNotes.Text);

                // 3. Aggregate ALL data for today for Excel
                var allSalesToday = _dbHelper.GetSales(_currentDate);
                var products = _dbHelper.GetProducts();

                // Aggregation Logic:
                // - Paid items: Aggregate by Product Name (Sum Quantities, Sum Prices). Client Name is empty/ignored.
                // - Pay Later items: Aggregate by Product Name AND Client Name.

                var aggregatedSales = new List<DailySalesSummary>();

                // 3a. Paid Sales (Group by Product)
                var paidSales = allSalesToday.Where(s => !s.IsPaidLater)
                    .GroupBy(s => s.ProductName)
                    .Select(g =>
                    {
                        var product = products.FirstOrDefault(p => p.Name == g.Key);
                        decimal price = product?.Price ?? 0;
                        int totalQty = g.Sum(x => x.Quantity);

                        return new DailySalesSummary
                        {
                            ProductName = g.Key,
                            IsPaidLater = false,
                            ClientName = "",
                            TotalQuantity = totalQty,
                            UnitPrice = price,
                            TotalPrice = totalQty * price
                        };
                    });
                aggregatedSales.AddRange(paidSales);

                // 3b. Pay Later Sales (Group by Product AND Client)
                var unpaidSales = allSalesToday.Where(s => s.IsPaidLater)
                    .GroupBy(s => new { s.ProductName, s.ClientName })
                    .Select(g =>
                    {
                        var product = products.FirstOrDefault(p => p.Name == g.Key.ProductName);
                        decimal price = product?.Price ?? 0;
                        int totalQty = g.Sum(x => x.Quantity);

                        return new DailySalesSummary
                        {
                            ProductName = g.Key.ProductName,
                            IsPaidLater = true,
                            ClientName = g.Key.ClientName,
                            TotalQuantity = totalQty,
                            UnitPrice = price,
                            TotalPrice = totalQty * price
                        };
                    });
                aggregatedSales.AddRange(unpaidSales);

                // 4. Update Excel Report
                ExcelReportService.UpdateDailyReport(aggregatedSales, _txtNotes.Text);

                // 5. Feedback
                MessageBox.Show("Changes saved and Excel report updated successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

                foreach (var pc in _productControls) pc.Reset();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error saving changes: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
