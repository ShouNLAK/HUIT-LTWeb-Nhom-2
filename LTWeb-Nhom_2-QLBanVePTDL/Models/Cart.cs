using System;
using System.Collections.Generic;
using System.Linq;

namespace LTWeb_Nhom_2_QLBanVePTDL.Models
{
    public class Cart
    {
        public List<CartItem> Items { get; set; }
        public string MaKhuyenMai { get; set; }
        public decimal TyLeGiamGia { get; set; }
        public decimal SoTienGiamToiDa { get; set; }
        public int MaPTTT { get; set; }

        public Cart()
        {
            Items = new List<CartItem>();
            MaPTTT = 1;
            TyLeGiamGia = 0;
            SoTienGiamToiDa = 0;
        }

        public decimal TamTinh
        {
            get
            {
                return Items.Sum(x => x.ThanhTien);
            }
        }

        public decimal TyLeGiamPTTT { get; set; }
        public decimal DonHangToiThieu { get; set; }

        public decimal GiamGiaPTTT
        {
            get
            {
                decimal tyLe = TyLeGiamPTTT > 0 ? TyLeGiamPTTT : 0m;
                if (tyLe <= 0)
                {
                    return 0;
                }
                return Math.Round(TamTinh * tyLe, 0, MidpointRounding.AwayFromZero);
            }
        }

        public decimal GiamGiaVoucher
        {
            get
            {
                if (string.IsNullOrEmpty(MaKhuyenMai))
                {
                    return 0;
                }
                if (DonHangToiThieu > 0 && TamTinh < DonHangToiThieu)
                {
                    return 0;
                }
                decimal giam = 0;
                if (TyLeGiamGia > 0)
                {
                    giam = TamTinh * TyLeGiamGia;
                    if (SoTienGiamToiDa > 0 && giam > SoTienGiamToiDa)
                    {
                        giam = SoTienGiamToiDa;
                    }
                }
                else if (SoTienGiamToiDa > 0)
                {
                    giam = SoTienGiamToiDa;
                }
                if (giam > TamTinh)
                {
                    giam = TamTinh;
                }
                return Math.Round(giam, 0, MidpointRounding.AwayFromZero);
            }
        }

        public decimal TongGiamGia
        {
            get
            {
                decimal tong = GiamGiaPTTT + GiamGiaVoucher;
                return tong > TamTinh ? TamTinh : tong;
            }
        }

        public decimal TongThanhToan
        {
            get
            {
                decimal total = TamTinh - TongGiamGia;
                return total > 0 ? total : 0;
            }
        }

        public void Them(CartItem item)
        {
            if (item == null)
            {
                return;
            }
            string maChoMoi = SoDoCho.LayMaCho(item.ThongTinChoNgoi);
            CartItem found = Items.FirstOrDefault(x =>
                x.MaChuyenDi == item.MaChuyenDi &&
                (!string.IsNullOrEmpty(maChoMoi)
                    ? string.Equals(SoDoCho.LayMaCho(x.ThongTinChoNgoi), maChoMoi, StringComparison.OrdinalIgnoreCase)
                    : string.Equals(x.ThongTinChoNgoi, item.ThongTinChoNgoi, StringComparison.OrdinalIgnoreCase)));
            if (found == null)
            {
                Items.Add(item);
            }
        }

        public void Tang(string id)
        {
            CartItem found = Items.FirstOrDefault(x => x.Id == id);
            if (found != null)
            {
                found.SoLuong += 1;
            }
        }

        public void Giam(string id)
        {
            CartItem found = Items.FirstOrDefault(x => x.Id == id);
            if (found != null)
            {
                found.SoLuong -= 1;
                if (found.SoLuong <= 0)
                {
                    Items.Remove(found);
                }
            }
        }

        public void Xoa(string id)
        {
            CartItem found = Items.FirstOrDefault(x => x.Id == id);
            if (found != null)
            {
                Items.Remove(found);
            }
        }

        public void XoaHet()
        {
            Items.Clear();
            MaKhuyenMai = null;
            TyLeGiamGia = 0;
            SoTienGiamToiDa = 0;
            DonHangToiThieu = 0;
        }
    }
}

