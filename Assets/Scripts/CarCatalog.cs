/// Data tiap mobil (diukur dari sprite sheet asset CraftPix).
/// Semua nilai px adalah piksel di dalam satu frame sprite.
public class CarDef
{
    public string name;
    public string folder;     // Resources/ZRR/Cars/<folder>
    public int frame;         // ukuran frame persegi (px)
    public float ppu;         // pixels per unit (menentukan ukuran mobil di dunia)
    public float rearX;       // posisi roda belakang terhadap tengah frame (px)
    public float frontX;      // posisi roda depan terhadap tengah frame (px)
    public float wheelPx;     // tinggi pusat roda dari dasar sprite (px) ~ radius roda
    public float contentX0;   // batas kiri isi sprite (px)
    public float contentW;    // lebar isi sprite (px)
    public float contentH;    // tinggi isi sprite (px)
}

public static class CarCatalog
{
    public static readonly CarDef[] All =
    {
        new CarDef { name = "JEEP",         folder = "Jeep_1",        frame = 192, ppu = 40f, rearX = -42f, frontX = 46f, wheelPx = 12f, contentX0 = 24f, contentW = 144f, contentH = 68f },
        new CarDef { name = "SURVIVOR SUV", folder = "Jeep_2",        frame = 256, ppu = 55f, rearX = -65f, frontX = 62f, wheelPx = 15f, contentX0 = 15f, contentW = 205f, contentH = 79f },
        new CarDef { name = "TAXI",         folder = "Passenger_car", frame = 192, ppu = 38f, rearX = -42f, frontX = 35f, wheelPx = 11f, contentX0 = 31f, contentW = 131f, contentH = 62f },
    };
}
