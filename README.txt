MOVIE ARCHIVE AND WATCHLIST
===========================

Group members:
- Ayberk Bulut     - 240401047
- Yakup Kıymaz     - 240401077
- Orkun Mutaf      - 240401081
- Arda Ahmet Sevin - 240401092

Requirements
------------
1. Windows 10 or 11
2. MySQL Server 8.x (https://dev.mysql.com/downloads/installer/)
3. .NET Desktop Runtime 8 (if missing, Windows offers to download it on first launch)

How to run
----------
1. Extract the zip file to a folder (do not run it from inside the zip).
2. Double-click FilmArsivi.exe.
3. Enter the MySQL "root" password of your computer in the window that opens
   (only needed once; the program remembers it).
4. The program creates the "film_arsivi" database by itself and loads the
   sample data (19 movies). No SQL script needs to be run manually.
   Note: If a database named "film_arsivi" already exists on your computer,
   it will be dropped and recreated.

Login
-----
Administrator account: admin@filmarsivi.com / admin123
Normal account for example: aa@filmarsivi.com / 123456
New user accounts can be created with the "Kayıt Ol" (Sign Up) button on the login screen.

Features
--------
- Login / sign up (passwords are stored as SHA-256 hashes)
- Profile: Watched list, Watchlist, highest-rated movies
- Browsing movies by genre, with search and sorting
- Movie details: poster, rating, adding to lists, comments
- Admin panel: add, update and delete movies (CRUD)
- Searching movies on TMDB and adding them with poster and details (requires internet)

Source code is in the "kaynak_kod" folder (open nesneproje.sln with Visual Studio).

Movie data and posters are provided by TMDB.
This product uses the TMDB API but is not endorsed or certified by TMDB.