using Microsoft.EntityFrameworkCore;
namespace TechZone.Infrastructure.Persistence.Seeders
{
    public static class ProductCatalogSeeder
    {
        private sealed record CategorySeed(string Name, string Description, string ImageUrl);

        private sealed record ProductSeed(
            string Name,
            string Description,
            decimal Price,
            int Stock,
            string ImageUrl,
            int SalesCount,
            int DaysAgo,
            string CategoryName);

        private static readonly CategorySeed[] CategorySeeds =
        {
            new("Claviers & souris", "Claviers, souris et périphériques de saisie pour le bureau et le gaming.", "/images/categories/claviers-souris.svg"),
            new("Composants PC", "Composants pour assembler ou faire évoluer un PC : cartes graphiques, processeurs, mémoire et stockage.", "/images/categories/composants-pc.svg"),
            new("Réseau & périphériques", "Routeurs, switches, répéteurs et adaptateurs réseau pour une connexion fiable.", "/images/categories/reseau-peripheriques.svg")
        };

        private static readonly ProductSeed[] Products =
        {
            new("ASUS Zenbook 14 OLED UX3405MA", "Ultrabook 14 pouces OLED 3K, Intel Core Ultra 7, 16 Go LPDDR5X et SSD 1 To. Châssis aluminium fin et autonomie pensée pour le travail nomade.", 4499.00m, 12, "/images/products/asus-zenbook-14-oled.webp", 38, 45, "Ordinateurs portables"),
            new("HP Spectre x360 14", "Convertible 14 pouces 2.8K tactile, Intel Core Ultra 7, 16 Go et SSD 1 To. Charnière 360°, stylet inclus et connectivité Thunderbolt 4.", 5299.00m, 7, "/images/products/hp-spectre-x360-14.jpg", 21, 60, "Ordinateurs portables"),
            new("Lenovo ThinkPad X1 Carbon Gen 12", "Ultrabook professionnel 14 pouces, Intel Core Ultra 7, 32 Go et SSD 1 To. Clavier ThinkPad, sécurité renforcée et autonomie longue durée.", 6499.00m, 5, "/images/products/lenovo-thinkpad-x1-carbon-gen12.webp", 14, 80, "Ordinateurs portables"),
            new("Dell XPS 13 9340", "Ultraportable 13,4 pouces InfinityEdge, Intel Core Ultra 7, 16 Go et SSD 512 Go. Design compact en aluminium et écran sans bordures.", 5499.00m, 8, "/images/products/dell-xps-13-9340.webp", 26, 35, "Ordinateurs portables"),
            new("Acer Swift Go 14", "Portable 14 pouces OLED, Intel Core Ultra 5, 16 Go et SSD 512 Go. Léger, réactif et adapté aux études comme au télétravail.", 3199.00m, 20, "/images/products/acer-swift-go-14.jpg", 47, 120, "Ordinateurs portables"),
            new("Apple MacBook Air 13\" M3", "MacBook Air 13 pouces avec puce Apple M3, 8 Go de mémoire unifiée et SSD 256 Go. Silencieux, léger et doté d'une grande autonomie.", 4799.00m, 10, "/images/products/apple-macbook-air-13-m3.webp", 55, 25, "Ordinateurs portables"),
            new("MSI Prestige 14 AI Evo", "Portable créatif 14 pouces, Intel Core Ultra 7, 32 Go et SSD 1 To. Écran QHD+ et accélération IA pour les flux de travail exigeants.", 4299.00m, 9, "/images/products/msi-prestige-14-ai-evo.jpg", 12, 50, "Ordinateurs portables"),
            new("HP Pavilion 15", "Portable 15,6 pouces Full HD, AMD Ryzen 7, 16 Go et SSD 512 Go. Polyvalent pour la bureautique, les études et le divertissement.", 2899.00m, 18, "/images/products/hp-pavilion-15.jpg", 63, 140, "Ordinateurs portables"),
            new("Lenovo IdeaPad Slim 5 15", "Portable fin 15,6 pouces, AMD Ryzen 5, 16 Go et SSD 512 Go. Clavier confortable et connectique complète pour un usage quotidien.", 2399.00m, 25, "/images/products/lenovo-ideapad-slim-5-15.jpg", 71, 160, "Ordinateurs portables"),
            new("ASUS TUF Gaming A15", "PC portable gaming 15,6 pouces 144 Hz, AMD Ryzen 7, GeForce RTX 4060, 16 Go et SSD 512 Go. Refroidissement renforcé et châssis militaire.", 4899.00m, 11, "/images/products/asus-tuf-gaming-a15.jpg", 33, 70, "Ordinateurs portables"),

            new("Apple iPhone 15 128 Go", "iPhone 15 avec écran Super Retina XDR 6,1 pouces, puce A16 Bionic et appareil photo 48 Mpx. USB-C et Dynamic Island.", 3699.00m, 15, "/images/products/apple-iphone-15.webp", 88, 30, "Smartphones"),
            new("Samsung Galaxy S24 256 Go", "Galaxy S24 avec écran Dynamic AMOLED 2X 120 Hz, Exynos 2400 et 8 Go de RAM. Galaxy AI et photo nightography.", 3299.00m, 13, "/images/products/samsung-galaxy-s24.webp", 76, 40, "Smartphones"),
            new("Xiaomi 14 256 Go", "Smartphone 6,36 pouces AMOLED 120 Hz, Snapdragon 8 Gen 3 et triple caméra Leica 50 Mpx. Charge rapide 90 W.", 2599.00m, 19, "/images/products/xiaomi-14.webp", 64, 55, "Smartphones"),
            new("Samsung Galaxy A55 5G 128 Go", "Galaxy A55 5G avec écran Super AMOLED 120 Hz, Exynos 1480 et 8 Go de RAM. Châssis métal et caméra 50 Mpx.", 1399.00m, 32, "/images/products/samsung-galaxy-a55.webp", 120, 90, "Smartphones"),
            new("Xiaomi Redmi Note 13 Pro 5G 256 Go", "Redmi Note 13 Pro 5G avec écran AMOLED 120 Hz, Snapdragon 7s Gen 2 et caméra 200 Mpx. Batterie 5100 mAh et charge 67 W.", 999.00m, 45, "/images/products/xiaomi-redmi-note-13-pro.webp", 154, 100, "Smartphones"),
            new("Google Pixel 8 128 Go", "Pixel 8 avec écran Actua 120 Hz, puce Google Tensor G3 et 8 Go de RAM. Photo computationnelle et 7 ans de mises à jour.", 2799.00m, 12, "/images/products/google-pixel-8.webp", 41, 65, "Smartphones"),
            new("OnePlus 12R 256 Go", "OnePlus 12R avec écran AMOLED 120 Hz, Snapdragon 8 Gen 2 et 16 Go de RAM. Batterie 5500 mAh et charge SuperVOOC 100 W.", 2199.00m, 16, "/images/products/oneplus-12r.webp", 37, 75, "Smartphones"),
            new("Apple iPhone 13 128 Go", "iPhone 13 avec écran Super Retina XDR 6,1 pouces, puce A15 Bionic et double caméra 12 Mpx. Autonomie solide et 5G.", 2499.00m, 22, "/images/products/apple-iphone-13.webp", 95, 210, "Smartphones"),
            new("Samsung Galaxy A15 128 Go", "Galaxy A15 avec écran Super AMOLED 90 Hz, Helio G99 et 4 Go de RAM. Batterie 5000 mAh et triple caméra 50 Mpx.", 749.00m, 60, "/images/products/samsung-galaxy-a15.webp", 180, 180, "Smartphones"),
            new("Oppo Reno 11 5G 256 Go", "Reno 11 5G avec écran AMOLED 120 Hz, Dimensity 7050 et 8 Go de RAM. Caméra portrait 32 Mpx et charge 67 W.", 1599.00m, 24, "/images/products/oppo-reno-11.webp", 58, 85, "Smartphones"),

            new("LG UltraGear 27GP850-B", "Moniteur gaming 27 pouces QHD 165 Hz, dalle Nano IPS 1 ms et compatibilité G-Sync/FreeSync. Connectique HDMI 2.0 et DisplayPort 1.4.", 1199.00m, 14, "/images/products/lg-ultragear-27gp850.jpg", 28, 110, "Écrans"),
            new("Samsung Odyssey G5 27\"", "Moniteur incurvé 27 pouces QHD 165 Hz, dalle VA 1 ms et HDR10. Design gaming et pied réglable.", 1099.00m, 17, "/images/products/samsung-odyssey-g5-27.jpg", 34, 130, "Écrans"),
            new("Dell UltraSharp U2723QE", "Moniteur professionnel 27 pouces 4K IPS Black, USB-C 90 W et hub intégré. Idéal pour la création et le multitâche.", 2199.00m, 8, "/images/products/dell-ultrasharp-u2723qe.jpg", 15, 95, "Écrans"),
            new("ASUS ProArt PA278QV", "Moniteur 27 pouces WQHD calibré d'usine, 100 % sRGB et 75 Hz. Connectique DisplayPort, HDMI et hub USB.", 1349.00m, 11, "/images/products/asus-proart-pa278qv.jpg", 19, 150, "Écrans"),
            new("Acer Nitro VG240Y", "Moniteur gaming 23,8 pouces Full HD 165 Hz, 0,5 ms et AMD FreeSync Premium. Deux HDMI 2.0 et DisplayPort.", 649.00m, 28, "/images/products/acer-nitro-vg240y.jpg", 66, 115, "Écrans"),
            new("MSI Optix G272", "Moniteur gaming 27 pouces Full HD 144 Hz, dalle IPS 1 ms et FreeSync. Design sans bordure et mode Night Vision.", 799.00m, 21, "/images/products/msi-optix-g272.jpg", 44, 125, "Écrans"),
            new("LG 32UN650-W", "Moniteur 32 pouces 4K UHD, dalle IPS HDR10 et 95 % DCI-P3. Pied réglable et connectique HDMI/DisplayPort.", 1799.00m, 9, "/images/products/lg-32un650.jpg", 23, 105, "Écrans"),
            new("HP E24 G5", "Moniteur professionnel 23,8 pouces Full HD, dalle IPS antireflet et 75 Hz. Pied ergonomique et hub USB.", 599.00m, 26, "/images/products/hp-e24-g5.jpg", 49, 145, "Écrans"),

            new("Anker PowerCore 20000 mAh", "Batterie externe 20 000 mAh avec charge rapide 20 W et double port USB. Recharge un smartphone plusieurs fois.", 149.00m, 75, "/images/products/anker-powercore-20000.webp", 210, 60, "Accessoires"),
            new("Logitech C920 HD Pro Webcam", "Webcam Full HD 1080p 30 fps avec autofocus et double micro stéréo. Compatible Zoom, Teams et Google Meet.", 249.00m, 42, "/images/products/logitech-c920-webcam.jpg", 132, 170, "Accessoires"),
            new("Sony WH-1000XM5", "Casque Bluetooth à réduction de bruit active, 30 heures d'autonomie et micros pour les appels. Audio haute résolution LDAC.", 1299.00m, 18, "/images/products/sony-wh-1000xm5.webp", 67, 45, "Accessoires"),
            new("JBL Tune 770NC", "Casque sans fil à réduction de bruit adaptative, 70 heures d'autonomie et charge rapide. Son JBL Pure Bass.", 379.00m, 55, "/images/products/jbl-tune-770nc.jpg", 143, 90, "Accessoires"),
            new("Anker 65W GaN Charger", "Chargeur GaN 65 W à trois ports, compatible USB-C Power Delivery. Compact et adapté aux laptops comme aux smartphones.", 129.00m, 90, "/images/products/anker-65w-gan-charger.webp", 240, 70, "Accessoires"),
            new("TP-Link UH700 USB Hub", "Hub USB 3.0 7 ports avec alimentation et transferts jusqu'à 5 Gb/s. Boîtier compact pour le bureau et les déplacements.", 119.00m, 64, "/images/products/tp-link-uh700-usb-hub.jpg", 118, 135, "Accessoires"),
            new("Samsung T7 Portable SSD 1 To", "SSD externe 1 To USB 3.2 Gen 2 jusqu'à 1050 Mo/s, chiffrement AES 256 bits et châssis aluminium.", 499.00m, 34, "/images/products/samsung-t7-portable-ssd-1tb.jpg", 81, 80, "Accessoires"),

            new("Logitech MX Keys S", "Clavier sans fil rétroéclairé avec frappe silencieuse, connectivité multi-appareils et autonomie longue durée.", 449.00m, 38, "/images/products/logitech-mx-keys-s.jpg", 96, 40, "Claviers & souris"),
            new("Logitech G502 X Plus", "Souris gaming sans fil Lightspeed avec capteur HERO 25K, 13 boutons programmables et éclairage RGB.", 399.00m, 31, "/images/products/logitech-g502-x-plus.jpg", 74, 55, "Claviers & souris"),
            new("Corsair K70 RGB MK.2", "Clavier mécanique gaming avec switches Cherry MX, châssis aluminium et rétroéclairage RGB par touche.", 499.00m, 19, "/images/products/corsair-k70-rgb-mk2.jpg", 52, 120, "Claviers & souris"),
            new("Razer DeathAdder V3", "Souris gaming filaire ultra-légère de 59 g, capteur Focus Pro 30K et switches optiques. Forme ergonomique pour droitiers.", 349.00m, 36, "/images/products/razer-deathadder-v3.jpg", 89, 65, "Claviers & souris"),
            new("Keychron K8 Pro", "Clavier mécanique sans fil 75 %, hot-swap et compatible QMK/VIA. Triple connectivité Bluetooth, filaire et 2,4 GHz.", 449.00m, 23, "/images/products/keychron-k8-pro.jpg", 43, 100, "Claviers & souris"),

            new("NVIDIA GeForce RTX 4070 SUPER 12 Go", "Carte graphique Ada Lovelace avec 12 Go GDDR6X, ray tracing et DLSS 3. Idéale pour le jeu 1440p et la création.", 2899.00m, 7, "/images/products/nvidia-rtx-4070-super.jpg", 18, 30, "Composants PC"),
            new("AMD Ryzen 7 7800X3D", "Processeur 8 cœurs/16 threads avec 3D V-Cache 96 Mo, socket AM5 et 120 W TDP. Référence pour le gaming.", 1599.00m, 10, "/images/products/amd-ryzen-7-7800x3d.jpg", 29, 50, "Composants PC"),
            new("Kingston Fury Beast 32 Go DDR5 6000", "Kit mémoire DDR5 32 Go (2x16 Go) à 6000 MT/s, profil EXPO/XMP et dissipateur bas profil.", 599.00m, 27, "/images/products/kingston-fury-beast-32gb-ddr5.jpg", 61, 75, "Composants PC"),
            new("Samsung 990 PRO 1 To NVMe", "SSD NVMe PCIe 4.0 M.2 1 To jusqu'à 7450 Mo/s en lecture, avec dissipateur optionnel et endurance élevée.", 549.00m, 30, "/images/products/samsung-990-pro-1tb.jpg", 77, 60, "Composants PC"),
            new("Corsair RM850e 850W 80+ Gold", "Alimentation modulaire 850 W certifiée 80 PLUS Gold, condensateurs japonais et mode zéro ventilateur.", 599.00m, 15, "/images/products/corsair-rm850e.jpg", 36, 110, "Composants PC"),

            new("TP-Link Archer AX55", "Routeur Wi-Fi 6 AX3000 bi-bande avec OFDMA, MU-MIMO et port 2,5 Gb/s. Couverture fiable pour la maison.", 449.00m, 33, "/images/products/tp-link-archer-ax55.jpg", 92, 70, "Réseau & périphériques"),
            new("TP-Link Deco X50 (pack de 2)", "Système mesh Wi-Fi 6 AX3000 pour 2 unités, couverture jusqu'à 350 m² et roaming transparent. Contrôle via l'application Deco.", 699.00m, 12, "/images/products/tp-link-deco-x50.jpg", 31, 85, "Réseau & périphériques"),
            new("Netgear GS308", "Switch Gigabit 8 ports plug-and-play, boîtier métal silencieux et économie d'énergie. Idéal pour un petit bureau ou le domicile.", 199.00m, 40, "/images/products/netgear-gs308.jpg", 87, 150, "Réseau & périphériques"),
            new("TP-Link RE550", "Répéteur Wi-Fi bi-bande AC1900 avec port Ethernet, indicateur de signal et configuration via l'application Tether.", 179.00m, 47, "/images/products/tp-link-re550.jpg", 104, 130, "Réseau & périphériques"),
            new("TP-Link UE300", "Adaptateur USB 3.0 vers Ethernet Gigabit, compact et compatible Windows, macOS et Linux. Idéal pour un laptop sans port RJ45.", 89.00m, 85, "/images/products/tp-link-ue300.jpg", 198, 95, "Réseau & périphériques")
        };

        public static async Task SeedAsync(ApplicationDbContext dbContext, CancellationToken cancellationToken = default)
        {
            var categories = await dbContext.Categories.ToListAsync(cancellationToken);
            var categoriesChanged = false;

            foreach (var seed in CategorySeeds)
            {
                var category = categories.FirstOrDefault(item =>
                    string.Equals(item.Name, seed.Name, StringComparison.OrdinalIgnoreCase));

                if (category is null)
                {
                    category = new Category
                    {
                        Name = seed.Name,
                        Description = seed.Description,
                        ImageUrl = seed.ImageUrl
                    };

                    dbContext.Categories.Add(category);
                    categories.Add(category);
                    categoriesChanged = true;
                }
                else if (string.IsNullOrWhiteSpace(category.ImageUrl) && !string.IsNullOrWhiteSpace(seed.ImageUrl))
                {
                    category.ImageUrl = seed.ImageUrl;
                    categoriesChanged = true;
                }
            }

            if (categoriesChanged)
            {
                await dbContext.SaveChangesAsync(cancellationToken);
            }

            var existingNames = await dbContext.Products
                .Select(product => product.Name)
                .ToListAsync(cancellationToken);

            var knownNames = new HashSet<string>(
                existingNames.Select(name => name.Trim()),
                StringComparer.OrdinalIgnoreCase);

            var now = DateTime.UtcNow;
            var productsToAdd = new List<Product>();

            foreach (var seed in Products)
            {
                if (!knownNames.Add(seed.Name.Trim()))
                {
                    continue;
                }

                var category = categories.First(item =>
                    string.Equals(item.Name, seed.CategoryName, StringComparison.OrdinalIgnoreCase));

                productsToAdd.Add(new Product
                {
                    Name = seed.Name,
                    Description = seed.Description,
                    Price = seed.Price,
                    Stock = seed.Stock,
                    ImageUrl = seed.ImageUrl,
                    SalesCount = seed.SalesCount,
                    CreatedAt = now.AddDays(-seed.DaysAgo),
                    CategoryId = category.Id
                });
            }

            if (productsToAdd.Count == 0)
            {
                return;
            }

            dbContext.Products.AddRange(productsToAdd);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
