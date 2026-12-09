using System;
using System.Collections.Generic;

namespace MyPet.Models;

public partial class Image
{
    public int ImageId { get; set; }

    public string FileName { get; set; } = null!;

    public string ContentType { get; set; } = null!;

    public byte[] Data { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<Article> Articles { get; set; } = new List<Article>();

    public virtual ICollection<Message> Messages { get; set; } = new List<Message>();

    public virtual ICollection<Pet> Pets { get; set; } = new List<Pet>();

    public virtual ICollection<Product> Products { get; set; } = new List<Product>();

    public virtual ICollection<Provider> Providers { get; set; } = new List<Provider>();

    public virtual ICollection<ShelterPet> ShelterPets { get; set; } = new List<ShelterPet>();
}
