namespace ObjetsTrouves.Views;
internal static class Ui
{
    public static void Round(Control control, int radius)
    {
        void Apply()
        {
            if (control.IsDisposed || control.Disposing || control.Width < 2 || control.Height < 2)
                return;
            int d = Math.Min(radius * 2, Math.Min(control.Width, control.Height));
            using var path = new System.Drawing.Drawing2D.GraphicsPath();
            path.AddArc(0, 0, d, d, 180, 90);
            path.AddArc(control.Width - d, 0, d, d, 270, 90);
            path.AddArc(control.Width - d, control.Height - d, d, d, 0, 90);
            path.AddArc(0, control.Height - d, d, d, 90, 90);
            path.CloseFigure();
            var old = control.Region;
            control.Region = new Region(path);
            old?.Dispose();
        }

        control.Resize += (_, _) => Apply();
        Apply();
    }

    public static void Fit(Form form)
    {
        form.Shown += (_, _) =>
        {
            var area = Screen.FromControl(form).WorkingArea;
            if (form.Width > area.Width || form.Height > area.Height)
            {
                form.AutoScrollMinSize = form.ClientSize;
                form.Size = new Size(Math.Min(form.Width, area.Width), Math.Min(form.Height, area.Height));
                form.Location = new Point(area.Left + (area.Width - form.Width) / 2, area.Top + (area.Height - form.Height) / 2);
            }
        };
    }

    public static void Error(Exception e) => MessageBox.Show(e.Message, "ObjetsTrouvés", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    public static void Grid(DataGridView g, params string[] columns)
    {
        g.AutoGenerateColumns = false;
        g.Columns.Clear();
        foreach (var c in columns)
            g.Columns.Add(new DataGridViewTextBoxColumn { Name = c, HeaderText = c, SortMode = DataGridViewColumnSortMode.NotSortable });
        g.EnableHeadersVisualStyles = false;
        g.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(91, 70, 190);
        g.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        g.ColumnHeadersHeight = (int)Math.Round(30 * g.DeviceDpi / 96d);
        g.RowTemplate.Height = (int)Math.Round(26 * g.DeviceDpi / 96d);
        g.BorderStyle = BorderStyle.None;
        g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        g.GridColor = Color.FromArgb(232, 230, 239);
        g.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(244, 245, 249);
        g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(238, 234, 250);
        g.DefaultCellStyle.SelectionForeColor = Color.FromArgb(91, 70, 190);
    }

    public static void Image(PictureBox box, Image? image)
    {
        var old = box.Image;
        box.Image = image;
        old?.Dispose();
    }
}
