# Kasir Restoran (Restaurant Cashier)

A desktop cashier application for a small restaurant, written in C# with a graphical interface.
It started as a console program (UTS project, Visual Programming) and was later converted into a
cross-platform GUI app that runs on **Windows and Linux**.

---

## Features

- Four menu items with prices shown in Indonesian Rupiah format (`Rp15.000`)
- Quantity input that only accepts valid numbers (1-999)
- Order table with price, quantity and subtotal per item
- Ordering the same menu twice merges the quantities into one row
- Remove a single item, or reset the whole order
- Live **total** and **change** (shows "Kurang Rp..." in red when payment is not enough)
- Payment validation (payment must be at least the total)
- Pop-up receipt (struk) with date and time

| Menu        | Price    |
|-------------|----------|
| Nasi Goreng | Rp15.000 |
| Mie Ayam    | Rp12.000 |
| Ayam Geprek | Rp18.000 |
| Es Teh      | Rp5.000  |

---

## Tech stack

| Item     | Detail                                      |
|----------|---------------------------------------------|
| Language | C#                                          |
| Platform | .NET (the project targets the installed SDK, e.g. `net10.0`) |
| UI       | [Avalonia UI](https://avaloniaui.net/) 11.2.3 (Fluent theme) |
| OS       | Windows, Linux (tested target: Ubuntu), macOS |

---

## Project structure

```
KasirRestoran/
├── KasirRestoran.csproj   # Project settings and Avalonia package references
├── Program.cs             # Entry point + App class (theme, creates the main window)
├── MainWindow.cs          # The whole cashier UI and logic
└── README.md
```

Inside `MainWindow.cs`:

| Part                          | Purpose                                              |
|-------------------------------|------------------------------------------------------|
| `MenuMakanan`, `ItemPesanan`  | Data models for a menu item and an ordered item      |
| `BangunTampilan()`            | Builds the layout (header, menu panel, order table, payment area) |
| `TambahPesanan()`             | Adds an item to the order (or merges quantities)     |
| `HapusItemTerpilih()`, `ResetPesananAsync()` | Remove an item / clear the order      |
| `HitungTotal()`, `PerbaruiTotal()`, `PerbaruiKembalian()` | Total and change calculation |
| `Bayar()`                     | Validates payment, shows the receipt, resets the order |
| `BuatStruk()`, `TampilkanStruk()` | Builds and displays the receipt                  |
| `Dialog()`                    | Message/confirmation pop-ups (replacement for `MessageBox`) |

---

## Program workflow

```mermaid
flowchart TD
    A[Start app] --> B[Select a menu item]
    B --> C[Set quantity 1-999]
    C --> D[Click + Tambah Pesanan]
    D --> E{Same menu already in order?}
    E -- Yes --> F[Add quantity to existing row]
    E -- No --> G[Add new row]
    F --> H[Update table and TOTAL]
    G --> H
    H --> I{Add more items?}
    I -- Yes --> B
    I -- No --> J[Type customer's payment]
    J --> K{Payment >= Total?}
    K -- No --> L[Show 'Kurang Rp...' / warning]
    L --> J
    K -- Yes --> M[Calculate change]
    M --> N[Show receipt]
    N --> O[Clear order for next customer]
    O --> B
```

### Step by step

1. **Choose a menu item** from the list on the left.
2. **Set the quantity** and press **+ Tambah Pesanan**. The item appears in the order table and the
   total updates immediately.
3. **Repeat** for more items. Use **Hapus Item** to remove the selected row or **Reset** to clear everything.
4. **Enter the customer's payment** in *Uang Bayar*. Both `50000` and `50.000` are accepted.
   The *Kembalian* label updates while typing.
5. Press **BAYAR & CETAK STRUK** (or Enter). If the payment is enough, the receipt window opens.
6. Close the receipt with **Selesai / Transaksi Baru**. The order is cleared for the next customer.

### Console version vs. GUI version

| Console version                     | GUI version                                   |
|-------------------------------------|-----------------------------------------------|
| Type menu number (1-4)              | Click an item in the menu list                |
| Type quantity, check `> 0`          | Number box limited to 1-999                   |
| `Tambah pesanan lagi? (Y/N)` loop   | **+ Tambah Pesanan** button, repeatable       |
| `Ringkasan Pesanan` printed         | Live order table and TOTAL                    |
| Payment `while (true)` loop         | Payment box with live change and validation   |
| Receipt printed in the terminal     | Receipt pop-up window                         |

---

## Development stages

1. **Original console program.**
   The starting point: a `Program.cs` with four parts (menu and ordering, total calculation,
   payment, receipt), using a `List<(string, int, int)>`, `switch`, `int.TryParse` validation and
   `CultureInfo("id-ID")` formatting.

2. **Analysis.**
   Each console action was listed and mapped to a GUI control (see the comparison table above) so
   that no behaviour was lost in the conversion.

3. **First GUI version: Windows Forms.**
   Built to match the request for a "cash register form app". The UI was written in code.
   Limitation: Windows Forms does not run on Linux.

4. **Cross-platform rewrite: Avalonia UI.**
   Because the target machine runs Ubuntu, the UI layer was rebuilt with Avalonia. The cashier
   logic, prices, validations and receipt format were kept. Pieces that Avalonia does not provide,
   such as `MessageBox`, were replaced with a custom `Dialog()` helper.

5. **Run instructions.**
   Install the .NET SDK, put the three files in one folder, run `dotnet run`.

6. **Bug fix: .NET version mismatch.**
   The project originally targeted `net8.0`, but the machine only had .NET 10 installed, which caused
   *"You must install or update .NET to run this application"*. Fix: change
   `<TargetFramework>` to `net10.0` (or install the .NET 8 SDK), then delete `bin/` and `obj/` and
   run again.

---

## How to run

### Requirements

- .NET SDK (8 or newer). The `TargetFramework` in `KasirRestoran.csproj` must match an installed
  version. Check with `dotnet --list-sdks`.
- Internet connection on the first run, to download the Avalonia packages.

### Ubuntu / Linux

```bash
sudo apt update && sudo apt install -y dotnet-sdk-8.0   # skip if .NET is already installed
cd KasirRestoran
dotnet run
```

### Windows

```powershell
cd KasirRestoran
dotnet run
```

### Build a standalone app

```bash
dotnet publish -c Release -r linux-x64 --self-contained -o publish/linux
dotnet publish -c Release -r win-x64   --self-contained -o publish/windows
```

---

## Troubleshooting

| Problem | Solution |
|---------|----------|
| `You must install or update .NET to run this application` | The `TargetFramework` in the `.csproj` does not match the installed runtime. Edit it (e.g. `net10.0`), then `rm -rf bin obj` and `dotnet run`. |
| Missing fonts / text not showing on Linux | `sudo apt install -y libfontconfig1 fonts-dejavu-core` |
| Build error after changing the target version | Delete the `bin` and `obj` folders and run `dotnet run` again. |

---

## Possible improvements

- Save transactions to a file or database (sales history)
- Print the receipt or export it to PDF
- Load the menu from a file so prices can be edited without changing code
- Add discount / tax calculation
