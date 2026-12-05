# VetClinicSystem — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci Numarası:** `B241210043`
- **Adı Soyadı:** `ÖMER FARUK ALADAĞ`
- **Ders Grubu:** `1-B`
- **GitHub Bağlantısı:** https://github.com/omrraldg/VetClinicSystem

---

## Proje Hakkında

VetClinicSystem, ASP.NET Core MVC kullanılarak geliştirilen çoklu klinik destekli bir Veteriner Kliniği Randevu ve Hasta Takip Sistemidir.

Sistem kapsamında:
- Veteriner klinikleri, çalışma saatleri ve sundukları hizmetler (süre ve ücretleriyle birlikte) yönetilebilir.
- Veteriner hekimlerin uzmanlık alanları, verebildikleri hizmetler ve müsaitlik saatleri tanımlanabilir.
- Hayvan sahipleri sisteme üye olarak birden fazla evcil hayvan kaydedebilir, aşı geçmişlerini ve yaklaşan aşılarını takip edebilir.
- Hayvan sahipleri uygun hekim ve saatlere randevu oluşturabilir; sistem hizmet süresini dikkate alarak çakışma kontrolü yapar.
- Veteriner hekimler ve yöneticiler randevuları onaylayabilir/reddedebilir, tamamlanan randevulara muayene notu ekleyebilir.
- REST API ile LINQ tabanlı filtreleme ve raporlama sunulur.
- MCP sunucusu aracılığıyla yapay zekâ asistanları doğrudan uygulama servislerine güvenli biçimde erişebilir.

## Kullanılan Teknolojiler

- Backend: ASP.NET Core MVC, C#
- Veritabanı ve ORM: PostgreSQL, Entity Framework Core, LINQ
- Kimlik Doğrulama ve Yetkilendirme: ASP.NET Core Identity (Admin, Veteriner, Üye rolleri)
- Yapay Zekâ Entegrasyonu: `ModelContextProtocol.AspNetCore` 
- Frontend: Bootstrap 5, HTML5, CSS3, JavaScript, jQuery

---

