namespace SchoolGether.Contracts.Identity;

public sealed record ProfilePhotoResize(string Mode = "crop", double Zoom = 1, double X = .5, double Y = .5);
