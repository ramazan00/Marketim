using System;

namespace Marketim.Hardware
{
    // USB barkod okuyucu genelde klavye gibi davranır.
    // Bu sınıf, ileride "global hook" vb. istersen altyapı olsun diye durur.
    public class BarcodeInputService
    {
        public event Action<string>? BarcodeRead;

        public void Simulate(string barcode) => BarcodeRead?.Invoke(barcode);
    }
}
