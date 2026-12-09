using System.ComponentModel.DataAnnotations.Schema;

namespace MyPet.Models;

// Extra read-only properties for the pages, next to the scaffolded classes (Scaffold-DbContext never
// overwrites this file). They are NOT columns: [NotMapped] tells EF Core to ignore them.
public partial class Provider
{
    // the name of the service: "Clinic", "Day Care", "Training", "Walking"
    [NotMapped]
    public string ServiceName
    {
        get
        {
            if (ProviderType == "DayCare") { return "Day Care"; }
            if (ProviderType == "Trainer") { return "Training"; }
            if (ProviderType == "Walker") { return "Walking"; }
            return ProviderType;    // "Clinic" (and "Shelter")
        }
    }

    // the Bootstrap icon of the service
    [NotMapped]
    public string Icon
    {
        get
        {
            if (ProviderType == "DayCare") { return "bi-sun"; }
            if (ProviderType == "Trainer") { return "bi-award"; }
            if (ProviderType == "Walker") { return "bi-person-walking"; }
            if (ProviderType == "Shelter") { return "bi-house-heart"; }
            return "bi-hospital";
        }
    }

    // the colour class of the service (from user.css): c-clinic, c-daycare, c-training, c-walking
    [NotMapped]
    public string ColourClass
    {
        get
        {
            if (ProviderType == "DayCare") { return "c-daycare"; }
            if (ProviderType == "Trainer") { return "c-training"; }
            if (ProviderType == "Walker") { return "c-walking"; }
            if (ProviderType == "Shelter") { return "c-adoption"; }
            return "c-clinic";
        }
    }

    // the first letters of the name, for the round avatar: "Omar Khaled" -> "OK"
    [NotMapped]
    public string Initials
    {
        get
        {
            string[] words = BusinessName.Split(' ');
            string letters = words[0].Substring(0, 1);
            if (words.Length > 1)
            {
                letters = letters + words[1].Substring(0, 1);
            }
            return letters.ToUpper();
        }
    }

    // the price as the customer reads it: "15 JD", "2 JD / hour", "5 JD / 30 min", "15 JD / session"
    [NotMapped]
    public string PriceText
    {
        get
        {
            if (Price == null) { return "No price yet"; }
            string jd = Price.Value.ToString("0.##") + " JD";
            if (ProviderType == "DayCare") { return jd + " / hour"; }
            if (ProviderType == "Walker") { return jd + " / 30 min"; }
            if (ProviderType == "Trainer") { return jd + " / session"; }
            return jd;
        }
    }
}

public partial class Pet
{
    // the Bootstrap icon of the pet type (Dog, Cat, Bird, Fish, Other)
    [NotMapped]
    public string Icon
    {
        get
        {
            if (PetType == "Dog") { return "bi-emoji-sunglasses"; }
            if (PetType == "Cat") { return "bi-emoji-smile"; }
            if (PetType == "Bird") { return "bi-feather"; }
            if (PetType == "Fish") { return "bi-water"; }
            return "bi-heart";
        }
    }
}

public partial class ShelterPet
{
    // the age as people say it: "6 months", "1 year", "1 year 6 months", "3 years"
    [NotMapped]
    public string AgeText
    {
        get
        {
            if (AgeMonths < 12)
            {
                return AgeMonths + (AgeMonths == 1 ? " month" : " months");
            }
            int years = AgeMonths / 12;
            int months = AgeMonths % 12;
            string text = years + (years == 1 ? " year" : " years");
            if (months > 0)
            {
                text = text + " " + months + (months == 1 ? " month" : " months");
            }
            return text;
        }
    }

    // the Bootstrap icon when there is no photo (shelters have dogs and cats only)
    [NotMapped]
    public string Icon
    {
        get
        {
            if (PetType == "Dog") { return "bi-emoji-sunglasses"; }
            return "bi-emoji-smile";
        }
    }
}

public partial class Article
{
    // "4 min read": about 200 words a minute, at least 1
    [NotMapped]
    public int ReadMinutes
    {
        get
        {
            int words = Content.Split(' ').Length;
            int minutes = words / 200;
            if (minutes < 1)
            {
                minutes = 1;
            }
            return minutes;
        }
    }

    // the icon of the category (shown when there is no cover photo)
    [NotMapped]
    public string Icon
    {
        get
        {
            if (Category == "Cat care") { return "bi-heart"; }
            if (Category == "Dog care") { return "bi-person-walking"; }
            if (Category == "Health") { return "bi-shield-plus"; }
            if (Category == "Nutrition") { return "bi-basket"; }
            if (Category == "Training") { return "bi-award"; }
            return "bi-house-heart";                     // Home & safety
        }
    }

    // the colour of the category (from user.css)
    [NotMapped]
    public string ColourClass
    {
        get
        {
            if (Category == "Cat care") { return "c-shop"; }
            if (Category == "Dog care") { return "c-walking"; }
            if (Category == "Health") { return "c-clinic"; }
            if (Category == "Nutrition") { return "c-daycare"; }
            if (Category == "Training") { return "c-training"; }
            return "c-adoption";
        }
    }
}

public partial class Booking
{
    // mypet keeps 10 % of every booking (the same rate as dbo.fn_Commission in the database)
    [NotMapped]
    public decimal Commission
    {
        get { return Math.Round(TotalPrice * 0.10m, 2); }
    }

    // what mypet pays the provider = the price - the commission (dbo.fn_ProviderPayout)
    [NotMapped]
    public decimal Payout
    {
        get { return TotalPrice - Commission; }
    }

    // a short line about the visit: "Vaccination", "Group session", "4 hours", "60 minutes"
    [NotMapped]
    public string VisitText
    {
        get
        {
            if (Reason != null) { return Reason; }
            if (SessionType != null) { return SessionType; }
            if (Hours != null) { return Hours + (Hours == 1 ? " hour" : " hours"); }
            if (DurationMinutes != null) { return DurationMinutes + " minutes"; }
            return "";
        }
    }
}

public partial class UserProfile
{
    // the first letters of the name, for the round avatar: "Sara Jawabreh" -> "SJ"
    [NotMapped]
    public string Initials
    {
        get
        {
            string[] words = FullName.Split(' ');
            string letters = words[0].Substring(0, 1);
            if (words.Length > 1)
            {
                letters = letters + words[1].Substring(0, 1);
            }
            return letters.ToUpper();
        }
    }
}
