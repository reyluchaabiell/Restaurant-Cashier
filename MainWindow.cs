using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;

namespace KasirRestoran;

// ==========================================
// MODEL DATA
// ==========================================

public record MenuMakanan(string Nama, int Harga);

public record ItemPesanan(string Nama, int Harga, int Jumlah)
{
    public int Subtotal => Harga * Jumlah;
}

// ==========================================
// JENDELA UTAMA KASIR
// ==========================================

public class MainWindow : Window
{
    // Format mata uang Indonesia
    private static readonly CultureInfo Budaya = CultureInfo.GetCultureInfo("id-ID");

    // Daftar menu (sama seperti versi terminal)
    private readonly List<MenuMakanan> daftarMenu = new()
    {
        new("Nasi Goreng", 15000),
        new("Mie Ayam", 12000),
        new("Ayam Geprek", 18000),
        new("Es Teh", 5000),
    };

    // Seluruh pesanan pelanggan
    private readonly ObservableCollection<ItemPesanan> pesanan = new();

    // Kontrol
    private readonly ListBox listMenu = new();
    private readonly NumericUpDown nudJumlah = new();
    private readonly ListBox listPesanan = new();
    private readonly TextBlock lblTotal = new();
    private readonly TextBlock lblKembalian = new();
    private readonly TextBox txtBayar = new();
    private readonly Button btnBayar;
    private readonly Button btnHapus;
    private readonly Button btnReset;

    public MainWindow()
    {
        Title = "Kasir Restoran";
        Width = 1050;
        Height = 680;
        MinWidth = 900;
        MinHeight = 600;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = Warna("#F3F4F6");

        // Gaya hover tombol berwarna (agar teks tetap putih saat disorot)
        DaftarkanGayaTombol("hijau", "#16A34A", "#15803D");
        DaftarkanGayaTombol("merah", "#DC2626", "#B91C1C");
        DaftarkanGayaTombol("biru", "#2563EB", "#1D4ED8");
        DaftarkanGayaTombol("abu", "#6B7280", "#4B5563");

        btnBayar = Tombol("BAYAR & CETAK STRUK", "#16A34A", "hijau");
        btnHapus = Tombol("Hapus Item", "#DC2626", "merah");
        btnReset = Tombol("Reset", "#6B7280", "abu");

        Content = BangunTampilan();
        PerbaruiTotal();
    }

    // ------------------------------------------
    // MEMBANGUN TAMPILAN
    // ------------------------------------------
    private Control BangunTampilan()
    {
        var root = new DockPanel();

        // ===== Header =====
        var header = new Border
        {
            Background = Warna("#1F2937"),
            Height = 64,
            Child = new TextBlock
            {
                Text = "KASIR RESTORAN",
                Foreground = Brushes.White,
                FontSize = 22,
                FontWeight = FontWeight.Bold,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(20, 0),
            }
        };
        DockPanel.SetDock(header, Dock.Top);

        // ===== Panel kiri (menu) =====
        listMenu.ItemsSource = daftarMenu;
        listMenu.SelectedIndex = 0;
        listMenu.ItemTemplate = new FuncDataTemplate<MenuMakanan>((m, _) =>
        {
            var sp = new StackPanel { Margin = new Thickness(6, 6), Spacing = 2 };
            sp.Children.Add(new TextBlock { Text = m?.Nama, FontWeight = FontWeight.SemiBold, FontSize = 15 });
            sp.Children.Add(new TextBlock { Text = m is null ? "" : Rp(m.Harga), Foreground = Brushes.Gray });
            return sp;
        });

        nudJumlah.Minimum = 1;
        nudJumlah.Maximum = 999;
        nudJumlah.Value = 1;
        nudJumlah.Increment = 1;
        nudJumlah.FormatString = "0";
        nudJumlah.FontSize = 18;

        var btnTambah = Tombol("+ Tambah Pesanan", "#2563EB", "biru");
        btnTambah.Click += (_, _) => TambahPesanan();

        var panelKiri = new Border
        {
            Width = 340,
            Background = Brushes.White,
            Padding = new Thickness(16),
            Child = new StackPanel
            {
                Spacing = 10,
                Children =
                {
                    new TextBlock { Text = "DAFTAR MENU", FontWeight = FontWeight.Bold, FontSize = 16 },
                    listMenu,
                    new TextBlock { Text = "Jumlah pesanan", Margin = new Thickness(0, 8, 0, 0) },
                    nudJumlah,
                    btnTambah,
                }
            }
        };
        DockPanel.SetDock(panelKiri, Dock.Left);

        // ===== Panel kanan (tabel pesanan + pembayaran) =====
        var panelKanan = new DockPanel { Margin = new Thickness(16) };

        // -- bagian bawah: total, bayar, kembalian, tombol
        lblTotal.FontSize = 28;
        lblTotal.FontWeight = FontWeight.Bold;
        lblTotal.HorizontalAlignment = HorizontalAlignment.Right;
        lblTotal.VerticalAlignment = VerticalAlignment.Center;

        txtBayar.FontSize = 20;
        txtBayar.TextAlignment = TextAlignment.Right;
        txtBayar.Watermark = "0";
        txtBayar.TextChanged += (_, _) => PerbaruiKembalian();
        txtBayar.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter) { e.Handled = true; Bayar(); }
        };

        lblKembalian.FontSize = 22;
        lblKembalian.FontWeight = FontWeight.Bold;
        lblKembalian.HorizontalAlignment = HorizontalAlignment.Right;
        lblKembalian.VerticalAlignment = VerticalAlignment.Center;

        btnBayar.Click += (_, _) => Bayar();
        btnHapus.Click += (_, _) => HapusItemTerpilih();
        btnReset.Click += async (_, _) => await ResetPesananAsync(konfirmasi: true);

        var barisTombol = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8,
            Margin = new Thickness(0, 10, 0, 0),
            Children = { btnReset, btnHapus, btnBayar }
        };

        var bawah = new Grid
        {
            Margin = new Thickness(0, 12, 0, 0),
            ColumnDefinitions = new ColumnDefinitions("*,*"),
            RowDefinitions = new RowDefinitions("52,52,52,Auto"),
        };
        Tempatkan(bawah, JudulLabel("TOTAL"), 0, 0);
        Tempatkan(bawah, lblTotal, 1, 0);
        Tempatkan(bawah, JudulLabel("UANG BAYAR (Rp)"), 0, 1);
        Tempatkan(bawah, txtBayar, 1, 1);
        Tempatkan(bawah, JudulLabel("KEMBALIAN"), 0, 2);
        Tempatkan(bawah, lblKembalian, 1, 2);
        Tempatkan(bawah, barisTombol, 0, 3, kolomSpan: 2);
        DockPanel.SetDock(bawah, Dock.Bottom);

        // -- tabel pesanan (header + daftar)
        var headerTabel = new Border
        {
            Background = Warna("#1F2937"),
            Padding = new Thickness(12, 10),
            Child = BuatBaris("Menu", "Harga", "Jumlah", "Subtotal", Brushes.White, FontWeight.Bold)
        };
        DockPanel.SetDock(headerTabel, Dock.Top);

        listPesanan.ItemsSource = pesanan;
        listPesanan.Background = Brushes.White;
        listPesanan.ItemTemplate = new FuncDataTemplate<ItemPesanan>((p, _) =>
            p is null
                ? new TextBlock()
                : BuatBaris(p.Nama, p.Harga.ToString("N0", Budaya), p.Jumlah.ToString(),
                            p.Subtotal.ToString("N0", Budaya), Brushes.Black, FontWeight.Normal));

        panelKanan.Children.Add(bawah);
        panelKanan.Children.Add(headerTabel);
        panelKanan.Children.Add(listPesanan); // terakhir = mengisi sisa ruang

        root.Children.Add(header);
        root.Children.Add(panelKiri);
        root.Children.Add(panelKanan);
        return root;
    }

    private static Grid BuatBaris(string a, string b, string c, string d, IBrush warna, FontWeight berat)
    {
        var g = new Grid { ColumnDefinitions = new ColumnDefinitions("*,110,70,120") };
        string[] teks = { a, b, c, d };
        for (int i = 0; i < 4; i++)
        {
            var tb = new TextBlock
            {
                Text = teks[i],
                Foreground = warna,
                FontWeight = berat,
                HorizontalAlignment = i == 0 ? HorizontalAlignment.Left : HorizontalAlignment.Right,
            };
            Grid.SetColumn(tb, i);
            g.Children.Add(tb);
        }
        return g;
    }

    private static TextBlock JudulLabel(string teks) => new()
    {
        Text = teks,
        FontWeight = FontWeight.Bold,
        FontSize = 15,
        Foreground = Warna("#4B5563"),
        VerticalAlignment = VerticalAlignment.Center,
    };

    private static void Tempatkan(Grid g, Control c, int kolom, int baris, int kolomSpan = 1)
    {
        Grid.SetColumn(c, kolom);
        Grid.SetRow(c, baris);
        if (kolomSpan > 1) Grid.SetColumnSpan(c, kolomSpan);
        g.Children.Add(c);
    }

    // ------------------------------------------
    // GAYA TOMBOL
    // ------------------------------------------
    private static IBrush Warna(string hex) => new SolidColorBrush(Color.Parse(hex));

    private static Button Tombol(string teks, string hex, string kelas)
    {
        var b = new Button
        {
            Content = teks,
            Background = Warna(hex),
            Foreground = Brushes.White,
            FontWeight = FontWeight.Bold,
            Padding = new Thickness(16, 12),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            CornerRadius = new CornerRadius(6),
        };
        b.Classes.Add(kelas);
        return b;
    }

    private void DaftarkanGayaTombol(string kelas, string normal, string hover)
    {
        foreach (var keadaan in new[] { ":pointerover", ":pressed" })
        {
            Styles.Add(new Style(x => x.OfType<Button>().Class(kelas).Class(keadaan)
                                       .Template().OfType<ContentPresenter>())
            {
                Setters =
                {
                    new Setter(ContentPresenter.BackgroundProperty, Warna(hover)),
                    new Setter(ContentPresenter.ForegroundProperty, Brushes.White),
                }
            });
        }
    }

    // ------------------------------------------
    // LOGIKA PEMESANAN
    // ------------------------------------------
    private async void TambahPesanan()
    {
        if (listMenu.SelectedItem is not MenuMakanan menu)
        {
            await Dialog("Kasir", "Pilih menu terlebih dahulu!");
            return;
        }

        int jumlah = (int)(nudJumlah.Value ?? 0);
        if (jumlah <= 0)
        {
            await Dialog("Kasir", "Jumlah pesanan harus lebih dari 0!");
            return;
        }

        // Jika menu yang sama sudah ada, gabungkan jumlahnya
        int idx = pesanan.ToList().FindIndex(p => p.Nama == menu.Nama);
        if (idx < 0)
            pesanan.Add(new ItemPesanan(menu.Nama, menu.Harga, jumlah));
        else
            pesanan[idx] = pesanan[idx] with { Jumlah = pesanan[idx].Jumlah + jumlah };

        nudJumlah.Value = 1;
        PerbaruiTotal();
    }

    private void HapusItemTerpilih()
    {
        if (listPesanan.SelectedItem is ItemPesanan item)
        {
            pesanan.Remove(item);
            PerbaruiTotal();
        }
    }

    private async Task ResetPesananAsync(bool konfirmasi)
    {
        if (konfirmasi && pesanan.Count > 0 &&
            !await Dialog("Reset", "Hapus semua pesanan?", "Ya", "Batal"))
            return;

        pesanan.Clear();
        txtBayar.Text = "";
        nudJumlah.Value = 1;
        PerbaruiTotal();
    }

    // ------------------------------------------
    // PERHITUNGAN & PEMBAYARAN
    // ------------------------------------------
    private int HitungTotal() => pesanan.Sum(p => p.Subtotal);

    private bool TryAmbilUangBayar(out int uang)
    {
        // Terima input seperti "50000" atau "50.000"
        string angka = new((txtBayar.Text ?? "").Where(char.IsDigit).ToArray());
        return int.TryParse(angka, out uang);
    }

    private void PerbaruiTotal()
    {
        lblTotal.Text = Rp(HitungTotal());
        btnBayar.IsEnabled = pesanan.Count > 0;
        btnHapus.IsEnabled = pesanan.Count > 0;
        PerbaruiKembalian();
    }

    private void PerbaruiKembalian()
    {
        int total = HitungTotal();

        if (!TryAmbilUangBayar(out int uang) || total == 0)
        {
            lblKembalian.Text = Rp(0);
            lblKembalian.Foreground = Warna("#1F2937");
            return;
        }

        if (uang < total)
        {
            lblKembalian.Text = $"Kurang {Rp(total - uang)}";
            lblKembalian.Foreground = Warna("#DC2626");
        }
        else
        {
            lblKembalian.Text = Rp(uang - total);
            lblKembalian.Foreground = Warna("#16A34A");
        }
    }

    private async void Bayar()
    {
        if (pesanan.Count == 0)
        {
            await Dialog("Kasir", "Belum ada pesanan!");
            return;
        }

        if (!TryAmbilUangBayar(out int uangBayar))
        {
            await Dialog("Pembayaran", "Input pembayaran tidak valid!");
            txtBayar.Focus();
            return;
        }

        int total = HitungTotal();
        if (uangBayar < total)
        {
            await Dialog("Pembayaran", "Uang pembayaran tidak mencukupi!\nSilakan masukkan pembayaran kembali.");
            txtBayar.Focus();
            txtBayar.SelectAll();
            return;
        }

        await TampilkanStruk(BuatStruk(total, uangBayar, uangBayar - total));
        await ResetPesananAsync(konfirmasi: false);
    }

    // ------------------------------------------
    // STRUK
    // ------------------------------------------
    private string BuatStruk(int total, int bayar, int kembalian)
    {
        const string garisTebal = "====================================";
        const string garisTipis = "------------------------------------";
        var sb = new StringBuilder();

        sb.AppendLine(garisTebal);
        sb.AppendLine("          STRUK PEMBELIAN");
        sb.AppendLine("          KASIR RESTORAN");
        sb.AppendLine(garisTebal);
        sb.AppendLine($"Tanggal : {DateTime.Now:dd/MM/yyyy HH:mm}");
        sb.AppendLine(garisTipis);
        sb.AppendLine("DAFTAR PESANAN:");
        sb.AppendLine(garisTipis);

        foreach (var item in pesanan)
        {
            sb.AppendLine(item.Nama);
            sb.AppendLine($"  {item.Jumlah} x {Rp(item.Harga)} = {Rp(item.Subtotal)}");
        }

        sb.AppendLine(garisTipis);
        sb.AppendLine($"TOTAL      : {Rp(total)}");
        sb.AppendLine($"BAYAR      : {Rp(bayar)}");
        sb.AppendLine($"KEMBALIAN  : {Rp(kembalian)}");
        sb.AppendLine(garisTebal);
        sb.AppendLine("       TERIMA KASIH!");
        sb.AppendLine("     SELAMAT MENIKMATI");
        sb.AppendLine(garisTebal);

        return sb.ToString();
    }

    private Task TampilkanStruk(string isi)
    {
        var dlg = new Window
        {
            Title = "Struk Pembelian",
            Width = 440,
            Height = 580,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
        };

        var teks = new TextBox
        {
            Text = isi,
            IsReadOnly = true,
            AcceptsReturn = true,
            FontFamily = new FontFamily("Consolas,DejaVu Sans Mono,Liberation Mono,monospace"),
            FontSize = 14,
            Margin = new Thickness(12),
        };

        var btn = Tombol("Selesai / Transaksi Baru", "#16A34A", "hijau");
        btn.Margin = new Thickness(12, 0, 12, 12);
        btn.Click += (_, _) => dlg.Close();
        DockPanel.SetDock(btn, Dock.Bottom);

        dlg.Content = new DockPanel { Children = { btn, teks } };
        return dlg.ShowDialog(this);
    }

    // ------------------------------------------
    // DIALOG PESAN (pengganti MessageBox)
    // ------------------------------------------
    private async Task<bool> Dialog(string judul, string pesan, string ok = "OK", string? batal = null)
    {
        var dlg = new Window
        {
            Title = judul,
            Width = 380,
            SizeToContent = SizeToContent.Height,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
        };

        var btnOk = new Button { Content = ok, MinWidth = 90, HorizontalContentAlignment = HorizontalAlignment.Center };
        btnOk.Click += (_, _) => dlg.Close(true);

        var tombol = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            HorizontalAlignment = HorizontalAlignment.Right,
        };
        if (batal is not null)
        {
            var btnBatal = new Button { Content = batal, MinWidth = 90, HorizontalContentAlignment = HorizontalAlignment.Center };
            btnBatal.Click += (_, _) => dlg.Close(false);
            tombol.Children.Add(btnBatal);
        }
        tombol.Children.Add(btnOk);

        dlg.Content = new StackPanel
        {
            Margin = new Thickness(20),
            Spacing = 20,
            Children = { new TextBlock { Text = pesan, TextWrapping = TextWrapping.Wrap }, tombol }
        };

        return await dlg.ShowDialog<bool>(this);
    }

    // Format Rupiah: Rp15.000
    private static string Rp(int nilai) => "Rp" + nilai.ToString("N0", Budaya);
}
