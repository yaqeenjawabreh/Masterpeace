This folder keeps only the website's DESIGN images: the banners (hero-*, svc-*, cta-yellow), the sign-in and
sign-up photos (auth-*), the admin photos (admin-*) and the small avatars (av-1/2/3).

The photos of the DATA are NOT here: product photos, shelter pets, article covers, the owners' pets, provider
profile photos and photos sent in the walker chat are stored IN the database (the Images table, VARBINARY(MAX)).
The pages show them with /Images/Show/<ImageID> (ImagesController). The sample ones are added by
database/03_sample_photos.sql, and new ones are uploaded from the forms (IFormFile, see Helpers/ImageHelper.cs).
