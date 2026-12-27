"""
    Fanfilm Add-on

    This program is free software: you can redistribute it and/or modify
    it under the terms of the GNU General Public License as published by
    the Free Software Foundation, either version 3 of the License, or
    (at your option) any later version.

    This program is distributed in the hope that it will be useful,
    but WITHOUT ANY WARRANTY; without even the implied warranty of
    MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
    GNU General Public License for more details.

    You should have received a copy of the GNU General Public License
    along with this program.  If not, see <http://www.gnu.org/licenses/>.
"""

import datetime
import json
import os
import re
import sys
import urllib
from threading import Thread
from xbmc import Actor, VideoStreamDetail
from xbmcplugin import addSortMethod, SORT_METHOD_UNSORTED

import requests

try:
    import urllib.parse as urllib
except:
    pass
from resources.lib.indexers import navigator
from ptw.libraries import cache
from ptw.libraries import cleantitle
from ptw.libraries import client
from ptw.libraries import control
from ptw.libraries import log_utils
from ptw.libraries import playcount
from ptw.libraries import trakt
from ptw.libraries import utils
from ptw.libraries import views
from ptw.libraries import apis
from ptw.libraries.utils import convert


params = (dict(urllib.parse_qsl(sys.argv[2].replace("?", ""))) if len(sys.argv) > 1 else dict())
action = params.get("action")


class movies:
    def __init__(self):
        ### BASE ###
        self.idx = True
        self.next_page = True
        self.meta = None
        self.list = []
        self.session = requests.Session()
        self.imdb_link = "http://www.imdb.com"
        self.trakt_link = "https://api.trakt.tv"
        self.tmdb_link = "https://api.themoviedb.org/"
        ### SETTINGS ###
        self.moviessort = control.setting("movies.sort")
        self.tmdbvote = control.setting("tmdbmovie.vote")
        if self.moviessort == "0":
            self.moviessort = "popularity.desc"
        elif self.moviessort == "1":
            self.moviessort = "primary_release_date.desc"
        self.user = str(control.setting("fanart.tv.user")) + str(control.setting("tm.user"))
        self.trakt_user = control.setting("trakt.user").strip()
        self.imdb_user = control.setting("imdb.user").replace("ur", "")
        self.lang = control.apiLanguage()["tmdb"]
        self.tm_user = control.setting("tm.user") or apis.tmdb_API
        self.tmdbuser = control.setting("tmdb.username") or "me"
        self.tmdb_sessionid = control.setting("tmdb.sessionid") or ""

        ## DATY ##
        self.datetime = datetime.datetime.utcnow() - datetime.timedelta(hours=5)
        self.systime = self.datetime.strftime("%Y%m%d%H%M%S%f")
        self.year_date = (self.datetime - datetime.timedelta(days=365)).strftime("%Y-%m-%d")
        self.today_date = self.datetime.strftime("%Y-%m-%d")
        self.today_date_cinema = self.datetime.strftime("%Y-%m-%d")
        self.hidecinema = control.setting("hidecinema")
        self.hidecinema_rollback = int(control.setting("hidecinema.rollback"))
        self.hidecinema_rollback2 = self.hidecinema_rollback * 30
        self.hidecinema_date = (datetime.date.today() - datetime.timedelta(days=self.hidecinema_rollback2)).strftime(
            "%Y-%m")
        self.cinemanow_date = datetime.date.today() - datetime.timedelta(60)
        if self.hidecinema == "true":
            self.today_date = self.hidecinema_date

        ### LINKI API DO TMDB ###
        self.metasearch = (self.tm_user, self.lang, self.today_date,)  # TODO dodatkowe ustawienia
        self.tmdb_movie_search = (
                "https://api.themoviedb.org/3/search/movie?api_key=%s&language=%s&sort_by=popularity.desc&query=%%s&page=1" % (
            self.tm_user, self.lang))
        self.tmdb_epg_search = (
                "https://api.themoviedb.org/3/search/movie?api_key=%s&language=%s&sort_by=popularity.desc&query=%%s&page=1" % (
            self.tm_user, self.lang))
        self.tmdb_discover = (
                "https://api.themoviedb.org/3/discover/movie?api_key=%s&language=%s&sort_by=%s&primary_release_date.lte=%s&vote_count.gte=%s&include_adult=false&include_video=false&%%s&page=1" % (
            self.tm_user, self.lang, self.moviessort, self.today_date, self.tmdbvote))
        self.tmdb_language = (
                "https://api.themoviedb.org/3/discover/movie?api_key=%s&language=%s&sort_by=%s&primary_release_date.lte=%s&include_adult=false&include_video=false&%%s&page=1" % (
            self.tm_user, self.lang, self.moviessort, self.today_date))
        self.tmdb_discover_year = (
                "https://api.themoviedb.org/3/discover/movie?api_key=%s&language=%s&sort_by=primary_release_date.asc&include_adult=false&include_video=false&page=1&primary_release_year=%%s&vote_count.gte=100&with_watch_monetization_types=flatrate" % (
            self.tm_user, self.lang))
        self.tmdb_discover_years = (
                "https://api.themoviedb.org/3/discover/movie?api_key=%s&language=%s&sort_by=popularity.desc&primary_release_date.gte=%%s&primary_release_date.lte=%%s&vote_count.gte=%s&include_adult=false&include_video=false&page=1" % (
            self.tm_user, self.lang, self.tmdbvote))
        self.tmdb_trending_link = (
                "https://api.themoviedb.org/3/trending/movie/week?api_key=%s&language=%s&primary_release_date.lte=%s&vote_count.gte=100&include_adult=false&include_video=false&page=1" % self.metasearch)
        self.tmdb_popular_link = (
                "https://api.themoviedb.org/3/movie/popular?api_key=%s&language=%s&primary_release_date.lte=%s&include_adult=false&include_video=false&page=1" % self.metasearch)
        self.tmdb_new_link = (
                "https://api.themoviedb.org/3/discover/movie?api_key=%s&language=%s&sort_by=primary_release_date.desc&primary_release_date.lte=%s&vote_count.gte=%s&include_adult=false&include_video=false&%%s&page=1" % (
            self.tm_user, self.lang, self.today_date, self.tmdbvote))
        self.tmdb_views_link = (
                "https://api.themoviedb.org/3/trending/movie/week?api_key=%s&language=%ssort_by=vote_count.desc&primary_release_date.lte=%s&vote_count.gte=1000&include_adult=false&include_video=false&page=1" % self.metasearch)
        self.tmdb_similar = (
                "https://api.themoviedb.org/3/movie/%%s/similar?api_key=%s&language=%s&sort_by=%s&primary_release_date.lte=%s&vote_count.gte=%s&include_adult=false&include_video=false&page=1" % (
            self.tm_user, self.lang, self.moviessort, self.today_date, self.tmdbvote))

        self.tmbd_cinema_link = (
                "https://api.themoviedb.org/3/discover/movie?api_key=%s&language=%s&sort_by=primary_release_date.desc&release_date.gte=%s&release_date.lte=%s&with_release_type=3&vote_count.gte=%s&include_adult=false&include_video=false&page=1" % (
            self.tm_user, self.lang, self.cinemanow_date, self.today_date_cinema, self.tmdbvote))
        self.tmdb_personid_link = (
                "https://api.themoviedb.org/3/search/person?api_key=%s&language=%s&query=%%s&page=1&include_adult=false" % (
            self.tm_user, self.lang))
        self.tmdb_person_link = (
                "https://api.themoviedb.org/3/person/%%s/movie_credits?api_key=%s&language=%s&page=1&include_adult=false" % (
            self.tm_user, self.lang))
        ### TMDB USER ###
        self.tmdb_user_lists = (
                "https://api.themoviedb.org/3/account/%s/lists?api_key=%s&language=%s&session_id=%s&page=1" % (
            self.tmdbuser, self.tm_user, self.lang, self.tmdb_sessionid))

        self.tmdb_lists_link = (
                "https://api.themoviedb.org/3/list/%%s?api_key=%s&language=%s&page=1&include_adult=false" % (
            self.tm_user, self.lang))
        self.tmdbuserwatchlist_link = (
                "https://api.themoviedb.org/3/account/%s/watchlist/movies?api_key=%s&language=%s&session_id=%s&page=1&sort_by=created_at.desc&page=1" % (
            self.tmdbuser, self.tm_user, self.lang, self.tmdb_sessionid))
        self.tmdbuserfavourite_link = (
                "https://api.themoviedb.org/3/account/%s/favorite/movies?api_key=%s&language=%s&session_id=%s&page=1&sort_by=created_at.desc&page=1" % (
            self.tmdbuser, self.tm_user, self.lang, self.tmdb_sessionid))

        ### SUPERINFO ###
        self.tmdb_arts = ("https://api.themoviedb.org/3/movie/{}/images?api_key={}".format("%s", self.tm_user, ))
        self.tmdb_providers = (
                "https://api.themoviedb.org/3/movie/%s/watch/providers?api_key=%s" % ("%s", self.tm_user))
        self.tmdb_by_imdb = (
                "https://api.themoviedb.org/3/find/%s?api_key=%s&external_source=imdb_id" % ("%s", self.tm_user))
        self.tmdb_api_link = (
                "https://api.themoviedb.org/3/movie/%s?api_key=%s&language=%s&append_to_response=credits,external_ids" % (
            "%s", self.tm_user, self.lang))
        self.tm_img_link = "https://image.tmdb.org/t/p/w%s%s"
        self.fanart_tv_user = (control.setting("fanart.tv.user") or apis.fanarttv_client_key)
        self.fanart_tv_API_key = (control.setting("fanart.tv.dev") or apis.fanarttv_API_key)
        self.fanart_tv_headers = {"api-key": self.fanart_tv_API_key, "client-key": self.fanart_tv_user, }
        self.fanart_tv_art_link = "http://webservice.fanart.tv/v3/movies/%s"
        self.fanart_tv_level_link = "https://webservice.fanart.tv/v3/level"  # ?
        self.tm_art_link = (
                "https://api.themoviedb.org/3/movie/%s/images?api_key=%s&language=en-US&include_image_language=en,%s,null" % (
            "%s", self.tm_user, self.lang))

        ## TRAKT - POJEDYNCZE LINKI ##
        self.traktlists_link = "http://api.trakt.tv/users/me/lists"
        self.traktlikedlists_link = "http://api.trakt.tv/users/likes/lists?limit=1000000"
        self.traktlist_link = "http://api.trakt.tv/users/%s/lists/%s/items"
        self.traktcollection_link = "http://api.trakt.tv/users/me/collection/movies"
        self.traktwatchlist_link = "http://api.trakt.tv/users/me/watchlist/movies"
        self.traktfeatured_link = "http://api.trakt.tv/recommendations/movies?limit=20"
        self.trending_link = "http://api.trakt.tv/movies/trending?limit=20&page=1"
        self.trakthistory_link = "http://api.trakt.tv/users/me/history/movies?limit=20&page=1"
        ## IMDB - POJEDYNCZE LINKI ##
        self.boxoffice_link = "https://api.trakt.tv/movies/boxoffice"
        self.imdblists_link = (
                "https://www.imdb.com/user/ur%s/lists?tab=all&sort=mdfd&order=desc&filter=titles" % self.imdb_user)
        self.imdb_awards = "https://www.imdb.com/search/title?groups=%s&sort=year,desc&count=20&start=1"
        self.imdblist_link = "https://www.imdb.com/list/%s/?view=detail&sort=alpha,asc&title_type=movie&count=20&start=1"
        self.imdblist2_link = "https://www.imdb.com/list/ls%s/?view=detail&sort=date_added,desc&title_type=movie&count=20&start=1"
        self.imdbwatchlist_link = (
                "https://www.imdb.com/user/ur%s/watchlist?sort=alpha,asc&count=20&start=1" % self.imdb_user)
        self.imdbwatchlist2_link = (
                "https://www.imdb.com/user/ur%s/watchlist?sort=date_added,desc&count=20&start=1" % self.imdb_user)
        self.imdbUserLists_link = "https://www.imdb.com/list/ls%s/?view=detail&sort=alpha,asc&title_type=movie&count=20&start=1"

    ### Katalogi filmów ###

    ## Języki ##\
    def languages(self):
        languages = [("Polski", "pl"), ("Afrykanerski", "af"), ("Albański", "sq"), ("Angielski", "en"), ("Arabski", "ar"), ("Azerski", "az"),
                    ("Białoruski", "be"), ("Bośniacki", "bs"), ("Bułgarski", "bg"), ("Chiński", "zh"), ("Chorwacki", "hr"),
                    ("Czeski", "cs"), ("Duński", "da"), ("Estoński", "et"), ("Fiński", "fi"), ("Francuski", "fr"),
                    ("Grecki", "el"), ("Gruziński", "ka"), ("Hebrajski", "he"), ("Hindi ", "hi"), ("Hiszpański", "es"),
                    ("Holenderski", "nl"), ("Irlandzki", "ga"), ("Islandzki", "is"), ("Japoński", "ja"), ("Koreański", "ko"),
                    ("Litewski", "lt"), ("Łotewski", "lv"), ("Macedoński", "mk"), ("Mołdawski", "mo"), ("Niemiecki", "de"), ("Norweski", "no"), ("Ormiański", "hy"),
                    ("Pendżabski", "pa"), ("Perski", "fa"), ("Portugalski", "pt"), ("Rosyjski", "ru"), ("Rumuński", "ro"),
                    ("Serbski", "sr"), ("Serbsko-chorwacki", "sh"), ("Słowacki", "sk"), ("Słoweński", "sl"),
                    ("Szwedzki", "sv"), ("Turecki", "tr"), ("Ukraiński", "uk"), ("Węgierski", "hu"), ("Włoski", "it"), ]

        for i in languages:
            self.list.append(
                {"name": i[0], "url": self.tmdb_language % ("with_original_language=" + i[1]), "image": "languages.png",
                 "action": "movies", })
        self.addDirectory(self.list)
        return self.list

    ## Certyfikaty ##
    def certifications(self):
        certificates = ["G", "PG", "PG-13", "R", "NC-17"]

        for i in certificates:
            self.list.append(
                {"name": str(i), "url": self.tmdb_discover % ("certification_country=US&certification=" + str(i)),
                 "image": "certificates.png", "action": "movies", })
        self.addDirectory(self.list)
        return self.list

    ## Lata ##
    def years(self):
        year = self.datetime.strftime("%Y")
        navigator.navigator().addDirectoryItem(32630, "movieYearsTop", "years.png", "DefaultMovies.png")
        for i in range(int(year) - 0, 1900, -1):
            self.list.append({"name": str(i), "url": self.tmdb_discover_year % (str(i)), "image": "years.png",
                              "action": "movies", })
        self.addDirectory(self.list)
        return self.list

    ## Lata TOP ##
    def years_top(self):
        year = self.datetime.strftime("%Y")
        dec = int(year[:3]) * 10
        for i in range(dec, 1890, -10):
            self.list.append({"name": str(i) + "-" + str(i + 9), "url": self.tmdb_discover_years % (str(i), str(i + 9)),
                              "image": "years.png", "action": "movies", })
        self.addDirectory(self.list)
        return self.list

    ## Gatunki ##
    def genres(self):
        genres = [("28", "Akcja", "Action.png"), ("12", "Przygodowy", "Adventure.png"),
                  ("16", "Animacja", "Animation.png"), ("35", "Komedia", "Comedy.png"), ("80", "Kryminał", "Crime.png"),
                  ("99", "Dokumentalny", "Documentary.png"), ("18", "Dramat", "Drama.png"),
                  ("10751", "Familijny", "Family.png"), ("14", "Fantasy", "Fantasy.png"),
                  ("36", "Historyczny", "History.png"), ("27", "Horror", "Horror.png"),
                  ("10402", "Muzyczny", "Music.png"), ("9648", "Tajemnica", "Mystery.png"),
                  ("10749", "Romans", "Romance.png"), ("878", "Sci-Fi", "Sci-Fi.png"),
                  ("53", "Thriller", "Thriller.png"), ("10752", "Wojenny", "War.png"),
                  ("37", "Western", "Western.png"), ]
        for i in genres:
            self.list.append({"name": i[1], "url": self.tmdb_discover % ("with_genres=" + i[0]), "image": i[2],
                              "action": "movies", })
        self.addDirectory(self.list)
        return self.list

    ## Nagrody ##
    def awards(self):
        awards = [("oscar_winner", "Oscary - najlepszy film", "oscar-winners.png"),
                  ("oscar_nominee", "Oscary - najlepszy film - nominowane", "oscar-winners.png",),
                  ("oscar_best_picture_winner", "Oscary - najlepszy reżyser", "oscar-winners.png",),
                  ("oscar_best_picture_nominees", "Oscary - najlepszy reżyser - nominowane", "oscar-winners.png",),
                  ("oscar_best_director_winner", "Oscary - wszystkie kategorie", "oscar-winners.png",),
                  ("oscar_best_director_nominees", "Oscary - wszystkie kategorie - nominowane", "oscar-winners.png",),
                  ("razzie_winner", "Złote Maliny", "razzie_winners.png"),
                  ("razzie_nominee", "Złote Maliny - nominowane", "razzie_winners.png"), ]
        for i in awards:
            self.list.append({"name": i[1], "url": self.imdb_awards % (i[0]), "image": i[2], "action": "movies", })
        self.addDirectory(self.list)
        return self.list

    ## Podobne filmy ##
    def similar(self, tmdb):
        movies.get(self, self.tmdb_similar % tmdb)

    ### SEARCH ###
    def search(self):
        # log_utils.log(f'{sys.argv=!r}')
        # navigator.navigator().addDirectoryItem('(odśwież)', "movieSearch", "search.png", "DefaultMovies.png")
        
        navigator.navigator().addDirectoryItem(32603, "movieSearchnew", "search.png", "DefaultMovies.png")

        from sqlite3 import dbapi2 as database

        dbcon = database.connect(control.searchFile)
        dbcur = dbcon.cursor()

        try:
            dbcur.executescript("CREATE TABLE IF NOT EXISTS movies (ID Integer PRIMARY KEY AUTOINCREMENT, term);")
        except:
            pass

        dbcur.execute("SELECT * FROM movies ORDER BY ID DESC")
        lst = []

        delete_option = False
        for (id, term) in dbcur.fetchall():
            if term not in str(lst):
                delete_option = True
                navigator.navigator().addDirectoryItem(
                    term,
                    "movieSearchterm&name=%s" % term,
                    "search.png",
                    "DefaultMovies.png", 
                    context=["Usuń z historii", "removeFromSearchHistory&term=%s" % term,],
                )
                lst += [term]
        dbcur.close()

        if delete_option:
            navigator.navigator().addDirectoryItem(32605, "clearCacheSearch", "tools.png", "DefaultAddonProgram.png")

        navigator.navigator().endDirectory()

    def search_new(self):
        
        t = control.lang(32010)
        k = control.keyboard("", t)
        k.doModal()
        q = k.getText() if k.isConfirmed() else None

        if q is None or q == "":
            return

        q = cleantitle.normalize(q)  # for polish characters
        

        from sqlite3 import dbapi2 as database

        dbcon = database.connect(control.searchFile)
        dbcur = dbcon.cursor()
        dbcur.execute("INSERT INTO movies VALUES (?,?)", (None, q))
        dbcon.commit()
        dbcur.close()

        movies.get(self, self.tmdb_movie_search % urllib.quote_plus(q))


    def search_term(self, name):
        
        movies.get(self, self.tmdb_movie_search % urllib.quote_plus(name))
        

    def search_epg(self, name, year):
        
        movies.get(self, self.tmdb_epg_search % (urllib.quote_plus(name) + "&year=" + (year or "")))
        

    ### SEARCH PERSONS ### TODO - historia
    def person(self):
        try:
            

            t = control.lang(32010)
            k = control.keyboard("", t)
            k.doModal()
            q = k.getText() if k.isConfirmed() else None

            if q is None or q == "":
                return

            q = cleantitle.normalize(q)  # for polish characters
            
            # url = self.persons_link + urllib.quote_plus(q)
            # url = '%s?action=moviePersons&url=%s' % (sys.argv[0], urllib.quote_plus(url))
            movies.persons(self, self.tmdb_personid_link % urllib.quote_plus(q))
            
        except Exception as e:
            print(e)
            return
    ## Osoby - wyszukiwanie##
    def persons(self, url):
        tmdb_results = requests.get(url).json()
        page = tmdb_results.get("page", 0)
        total = tmdb_results.get("total_pages", 0)
        # if page < total and "page=" in url:
        #     next = re.sub(r"page=\d+", f"page={page + 1}", url)
        # else:
        #     next = ""
        for item in tmdb_results["results"]:
            if item.get("known_for_department") == "Acting":
                if item.get("profile_path"):
                    photo = str("http://www.themoviedb.org/t/p/w300_and_h450_bestv2" + item.get("profile_path", ""))
                else:
                    photo = "people.png"
                self.list.append(
                    {"name": item.get("name"), "url": self.tmdb_person_link % str(item.get("id")), "image": photo,
                     "action": "movies", })

        self.list = sorted(self.list, key=lambda k: utils.title_key(k["name"]))
        self.addDirectory(self.list)
        return self.list
        
    ### SCRAPERY API/STRON ###

    ### TMDB ###
    def tmdb_list(self, url):
        media_list = []

        tmdb_results = requests.get(url).json()
        page = tmdb_results.get("page", 0)
        total = tmdb_results.get("total_pages", 0)

        if page < total and "page=" in url:
            next = re.sub(r"page=\d+", f"page={page + 1}", url)
        else:
            next = ""

        if not self.idx and "/watchlist/" in url:
            tmdb_results = {'results': []}
            for next_page in range(1, total + 1):
                next_url = re.sub(r"page=\d+", f"page={next_page}", url)
                tmdb_results_tmp = requests.get(next_url).json()
                [tmdb_results['results'].append(x) for x in tmdb_results_tmp['results']]

        if "results" in tmdb_results:
            items = tmdb_results["results"]
        elif "items" in tmdb_results:
            items = tmdb_results["items"]
        elif "parts" in tmdb_results:
            items = tmdb_results["parts"]
        elif "cast" in tmdb_results:
            items = tmdb_results["cast"]

        for item in items:
            # if item.get('original_language') != 'ru':
            if item.get("media_type") != "tv":
                media_list.append({"title": item.get("title", ""), "originaltitle": item.get("original_title", ""),
                                   "year": item.get("release_date", "")[0:4], "tmdb": str(item.get("id", "")),
                                   "plot": item.get("overview", ""), "votes": item.get("vote_count", ""),
                                   "rating": item.get("vote_average", ""), "tvdb": "0", "imdb": "0", "poster": "0",
                                   "next": next, })

        media_list = self.worker(media_list)

        return media_list

    ### TRAKT ###
    def trakt_list(self, url, user):
        try:
            page_max_items = 20
            pagination = 0
            if not "TRAKTNEXT" in url:
                pass
            else:
                pagination = str(url).split("TRAKTNEXT=")[1]
                url = str(url).split("TRAKTNEXT=")[0]
            media_list = []
            q = dict(urllib.parse_qsl(urllib.urlsplit(url).query))
            # tmdb_results = self.find_Movie_ID(q['query'])
            q.update({"extended": "full"})
            q = (urllib.urlencode(q)).replace("%2C", ",")
            u = url.replace("?" + urllib.urlparse(url).query, "") + "?" + q
            # u2 = f'https://api.trakt.tv/search/tmdb/%s?type=movie'

            result = trakt.getTraktAsJson(u)
            result2 = []
            for i in result:
                try:
                    if i.get('movie'):
                        result2.append(i)
                    elif i.get('ids'):
                        result2.append(i)
                except Exception:
                    pass
            try:
                if "/users/" in url and "/collection/" in url:
                    result2 = sorted(result2, key=lambda k: utils.title_key(k['movie']["title"]))
            except:
                pass
            # result = convert(result)
            items = []
            if not self.idx:
                page_max_items = 10000
            for i in result2[int(pagination):int(pagination) + page_max_items]:
                try:
                    items.append(i["movie"])
                except Exception:
                    pass
            if len(items) == 0:
                items = result2
        except Exception as e:
            pass

        try:
            q = dict(urllib.parse_qsl(urllib.urlsplit(url).query))
            if not int(q["limit"]) == len(items):
                raise Exception()
            q.update({"page": str(int(q["page"]) + 1)})
            q = (urllib.urlencode(q)).replace("%2C", ",")
            next = url.replace("?" + urllib.urlparse(url).query, "") + "?" + q
        except:
            next = ""

        if not next and self.idx:
            if len(result2[int(pagination):int(pagination) + 21]) == 21:
                next = url + "TRAKTNEXT=" + str(int(pagination) + page_max_items)
            else:
                self.next_page = False

        for item in items:
            try:
                title = item["title"]
                title = client.replaceHTMLCodes(title)

                year = item["year"]
                year = re.sub("[^0-9]", "", str(year))
                year_now = self.datetime.strftime("%Y")

                if int(year) > int(year_now):
                    raise Exception()

                imdb = item["ids"]["imdb"]
                if imdb is None or imdb == "":
                    raise Exception()
                imdb = "tt" + re.sub("[^0-9]", "", str(imdb))
                tmdb = str(item.get("ids", {}).get("tmdb", 0))

                try:
                    premiered = item["released"]
                except:
                    premiered = "0"
                try:
                    premiered = re.compile(r"(\d{4}-\d{2}-\d{2})").findall(premiered)[0]
                except:
                    premiered = "0"

                try:
                    genre = item["genres"]
                except:
                    genre = "0"
                genre = [i.title() for i in genre]
                if not genre:
                    genre = "0"
                genre = " / ".join(genre)

                try:
                    duration = str(item["runtime"])
                except:
                    duration = "0"
                if duration is None:
                    duration = "0"

                try:
                    rating = str(item["rating"])
                except:
                    rating = "0"
                if rating is None or rating == "0.0":
                    rating = "0"

                try:
                    votes = str(item["votes"])
                except:
                    votes = "0"
                try:
                    votes = str(format(int(votes), ",d"))
                except:
                    pass
                if votes is None:
                    votes = "0"

                try:
                    mpaa = item["certification"]
                except:
                    mpaa = "0"
                if mpaa is None:
                    mpaa = "0"

                try:
                    plot = item["overview"]
                except:
                    plot = "0"
                if plot is None:
                    plot = "0"
                plot = client.replaceHTMLCodes(plot)

                try:
                    tagline = item["tagline"]
                except:
                    tagline = "0"
                if tagline is None:
                    tagline = "0"
                tagline = client.replaceHTMLCodes(tagline)

                media_list.append(
                    {"title": title, "originaltitle": title, "year": year, "premiered": premiered, "genre": genre,
                     "duration": duration, "rating": rating, "votes": votes, "mpaa": mpaa, "plot": plot,
                     "tagline": tagline, "imdb": imdb, "tmdb": tmdb, "tvdb": "0", "poster": "0", "next": next, })
            except:
                pass
        media_list = self.worker(media_list)

        return media_list

    ### IMDB ###
    def imdb_list(self, url):
        media_list = []
        try:
            for i in re.findall(r"date\[(\d+)]", url):
                url = url.replace("date[%s]" % i,
                                  (self.datetime - datetime.timedelta(days=int(i))).strftime("%Y-%m-%d"), )

            def imdb_watchlist_id(url):
                return client.parseDOM(client.request(url), "meta", ret="content", attrs={"property": "pageId"}, )[0]

            if url == self.imdbwatchlist_link:
                url = cache.get(imdb_watchlist_id, 8640, url)
                url = self.imdblist_link % url

            elif url == self.imdbwatchlist2_link:
                url = cache.get(imdb_watchlist_id, 8640, url)
                url = self.imdblist2_link % url
            result = client.request(url)
            # result = result.replace("\n", " ")
            items = client.parseDOM(result, "div", attrs={"class": "lister-item .+?"})
            items += client.parseDOM(result, "div", attrs={"class": "list_item.+?"})
        except:
            return

        try:
            next = client.parseDOM(result, "a", ret="href", attrs={"class": ".+?ister-page-nex.+?"})

            if len(next) == 0:
                next = client.parseDOM(result, "div", attrs={"class": "pagination"})[0]
                next = zip(client.parseDOM(next, "a", ret="href"), client.parseDOM(next, "a"))
                next = [i[0] for i in next if "Next" in i[1]]

            next = url.replace(urllib.urlparse(url).query, urllib.urlparse(next[0]).query)
            next = client.replaceHTMLCodes(next)
        #            next = next.encode("utf-8")
        except:
            next = ""

        for item in items:
            try:
                title = client.parseDOM(item, "a")[1]
                title = client.replaceHTMLCodes(title)
                #                title = title.encode("utf-8").decode()

                year = client.parseDOM(item, "span", attrs={"class": "lister-item-year.+?"})
                year += client.parseDOM(item, "span", attrs={"class": "year_type"})
                try:
                    if type(year) == list:
                        year = year[0]
                    year = re.compile(r"(\d{4})").findall(year)[0]
                except:
                    year = "0"
                #                year = year.encode("utf-8")

                if int(year) > int(self.datetime.strftime("%Y")):
                    raise Exception()

                imdb = client.parseDOM(item, "a", ret="href")[0]
                imdb = re.findall(r"(tt\d*)", imdb)[0]
                #                imdb = imdb.encode("utf-8")
                try:
                    poster = client.parseDOM(item, "img", ret="loadlate")[0]
                except:
                    poster = "0"
                if "/nopicture/" in poster:
                    poster = "0"
                poster = re.sub(r"(?:_SX|_SY|_UX|_UY|_CR|_AL)(?:\d+|_).+?\.", "_SX500.", poster)
                poster = client.replaceHTMLCodes(poster)
                #                poster = poster.encode("utf-8")

                try:
                    genre = client.parseDOM(item, "span", attrs={"class": "genre"})[0]
                except:
                    genre = "0"
                genre = " / ".join([i.strip() for i in genre.split(",")])
                if genre == "":
                    genre = "0"
                genre = client.replaceHTMLCodes(genre)
                #                genre = genre.encode("utf-8")

                try:
                    duration = re.findall(r"(\d+?) min(?:s|)", item)[-1]
                except:
                    duration = "0"
                #                duration = duration.encode("utf-8")

                rating = "0"
                try:
                    rating = client.parseDOM(item, "span", attrs={"class": "rating-rating"})[0]
                except:
                    pass
                try:
                    rating = client.parseDOM(rating, "span", attrs={"class": "value"})[0]
                except:
                    rating = "0"
                try:
                    rating = client.parseDOM(item, "div", ret="data-value", attrs={"class": ".*?imdb-rating"})[0]
                except:
                    pass
                if rating == "" or rating == "-":
                    rating = "0"
                rating = client.replaceHTMLCodes(rating)
                #                rating = rating.encode("utf-8")

                try:
                    votes = client.parseDOM(item, "div", ret="title", attrs={"class": ".*?rating-list"})[0]
                except:
                    votes = "0"
                try:
                    votes = re.findall(r"\((.+?) vote(?:s|)\)", votes)[0]
                except:
                    votes = "0"
                if votes == "":
                    votes = "0"
                votes = client.replaceHTMLCodes(votes)
                #                votes = votes.encode("utf-8")

                try:
                    mpaa = client.parseDOM(item, "span", attrs={"class": "certificate"})[0]
                except:
                    mpaa = "0"
                if mpaa == "" or mpaa == "NOT_RATED":
                    mpaa = "0"
                mpaa = mpaa.replace("_", "-")
                mpaa = client.replaceHTMLCodes(mpaa)
                #                mpaa = mpaa.encode("utf-8")

                try:
                    director = re.findall(r"Director(?:s|):(.+?)(?:\||</div>)", item)[0]
                except:
                    director = "0"
                director = client.parseDOM(director, "a")
                director = " / ".join(director)
                if director == "":
                    director = "0"
                director = client.replaceHTMLCodes(director)
                #                director = director.encode("utf-8")

                try:
                    cast = re.findall(r"Stars(?:s|):(.+?)(?:\||</div>)", item)[0]
                except:
                    cast = "0"
                cast = client.replaceHTMLCodes(cast)
                #                cast = cast.encode("utf-8")
                cast = client.parseDOM(cast, "a")
                if not cast:
                    cast = "0"

                plot = "0"
                try:
                    plot = client.parseDOM(item, "p", attrs={"class": "text-muted"})[0]
                except:
                    pass
                try:
                    plot = client.parseDOM(item, "div", attrs={"class": "item_description"})[0]
                except:
                    pass
                plot = plot.rsplit("<span>", 1)[0].strip()
                plot = re.sub("<.+?>|</.+?>", "", plot)
                if plot == "":
                    plot = "0"
                plot = client.replaceHTMLCodes(plot)
                #                plot = plot.encode("utf-8")

                media_list.append(
                    {"title": title, "originaltitle": title, "year": year, "genre": genre, "duration": duration,
                     "rating": rating, "votes": votes, "mpaa": mpaa, "director": director, "cast": cast, "plot": plot,
                     "tagline": "0", "imdb": imdb, "tmdb": "0", "tvdb": "0", "poster": poster, "next": next, })
            except Exception as e:
                print(e)
                pass
        media_list = self.worker(media_list)

        return media_list

    ### MOJE FILMY - LISTY FILMÓW ###
    ## Listy Użytkownika (TRAKT + IMDB + TMDB)
    def userlists(self):
        try:
            userlists = []
            if not trakt.getTraktCredentialsInfo():
                raise Exception()  # activity = trakt.getActivity()
        except:
            pass
        try:
            self.list = []
            if self.imdb_user == "":
                raise Exception()
            userlists += cache.get(self.imdb_user_list, 24, self.imdblists_link)
        except:
            pass
        try:
            self.list = []
            if self.tmdb_sessionid == "":
                raise Exception()
            userlists += cache.get(self.tmdblist, 24, self.tmdb_user_lists)
        except:
            pass
        try:
            self.list = []
            if not trakt.getTraktCredentialsInfo():
                raise Exception()
            try:
                cache_timeout = cache.timeout(self.trakt_user_list, self.traktlists_link, self.trakt_user)
                if not cache_timeout:
                    userlists += cache.get(self.trakt_user_list, 24, self.traktlists_link, self.trakt_user)
                else:
                    if trakt.getActivity() > cache.timeout(self.trakt_user_list, self.traktlists_link, self.trakt_user):
                        raise Exception()
                    else:
                        userlists += cache.get(self.trakt_user_list, 24, self.traktlists_link, self.trakt_user)
            except Exception:
                userlists += cache.get(self.trakt_user_list, 0, self.traktlists_link, self.trakt_user)
        except:
            pass

        try:
            self.list = []
            if not trakt.getTraktCredentialsInfo():
                raise Exception()
            try:
                cache_timeout = cache.timeout(self.trakt_user_list, self.traktlikedlists_link, self.trakt_user)
                if not cache_timeout:
                    userlists += cache.get(self.trakt_user_list, 24, self.traktlikedlists_link, self.trakt_user)
                else:
                    if trakt.getActivity() > cache.timeout(self.trakt_user_list, self.traktlikedlists_link,
                                                           self.trakt_user):
                        raise Exception()
                    else:
                        userlists += cache.get(self.trakt_user_list, 24, self.traktlikedlists_link, self.trakt_user)
            except Exception:
                userlists += cache.get(self.trakt_user_list, 0, self.traktlikedlists_link, self.trakt_user)
        except:
            pass

        self.list = userlists
        for i in range(0, len(self.list)):
            self.list[i].update({"action": "movies"})
        self.list = sorted(self.list, key=lambda k: utils.title_key(k["name"]))
        self.addDirectory(self.list, queue=True)
        return self.list

    ### TRAKT ###
    def trakt_user_list(self, url, user):
        try:
            items = trakt.getTraktAsJson(url)
        except:
            pass

        for item in items:
            try:
                try:
                    name = item["list"]["name"]
                except:
                    name = item["name"]
                name = client.replaceHTMLCodes(name)

                try:
                    url = (trakt.slug(item["list"]["user"]["username"]), item["list"]["ids"]["slug"],)
                except:
                    url = ("me", item["ids"]["slug"])
                url = self.traktlist_link % url
                #                url = url.encode("utf-8")

                self.list.append({"name": name, "url": url, "context": url, "image": "trakt.png", })
            except:
                pass

        self.list = sorted(self.list, key=lambda k: utils.title_key(k["name"]))

        return self.list

    ## TMDB##
    def tmdblist(self, url):
        # url = self.tmdb_user_lists
        tmdb_results = requests.get(url).json()
        page = tmdb_results.get("page", 0)
        total = tmdb_results.get("total_pages", 0)
        if page < total and "page=" in url:
            next = re.sub(r"page=\d+", f"page={page + 1}", url)
        else:
            next = ""
        if "results" in tmdb_results:
            items = tmdb_results["results"]
        elif "items" in tmdb_results:
            items = tmdb_results["items"]
        elif "parts" in tmdb_results:
            items = tmdb_results["parts"]
        elif "cast" in tmdb_results:
            items = tmdb_results["cast"]
        for item in items:
            # if item.get('original_language') != 'ru':
            self.list.append({"name": item.get("name"), "url": self.tmdb_lists_link % str(item.get("id")),
                              "context": self.tmdb_lists_link % str(item.get("id")), "image": "tmdb.png", })
        #        self.addDirectory(self.list)
        self.list = sorted(self.list, key=lambda k: utils.title_key(k["name"]))

        return self.list

    ### IMDB ###
    def imdb_user_list(self, url):
        try:
            result = client.request(url)
            items = client.parseDOM(result, "li", attrs={"class": "ipl-zebra-list__item user-list"})
        except:
            pass

        for item in items:
            try:
                name = client.parseDOM(item, "a")[0]
                name = client.replaceHTMLCodes(name)
                #                name = name.encode("utf-8")

                url = client.parseDOM(item, "a", ret="href")[0]
                url = url.split("/list/", 1)[-1].strip("/")
                url = self.imdblist_link % url
                url = client.replaceHTMLCodes(url)
                #                url = url.encode("utf-8")

                self.list.append({"name": name, "url": url, "context": url, "image": "imdb.png", })
            except:
                pass

        self.list = sorted(self.list, key=lambda k: utils.title_key(k["name"]))
        return self.list

    ### GET ###
    def get(self, url, idx=True, create_directory=True):
        self.idx = idx
        # sys.path.append("D:\PyCharm 2022.1.4\debug-eggs\pydevd-pycharm.egg")
        # import pydevd_pycharm
        # pydevd_pycharm.settrace('localhost', port=5678, stdoutToServer=True, stderrToServer=True)
        try:
            # convert "meta" URL (like `tmdb_trending`) to full URL (like link form `self.tmdb_trending_link`)
            url = getattr(self, url + "_link", url)
            u = urllib.urlparse(url).netloc.lower()

            if u in self.trakt_link and "/users/" in url:
                try:
                    if url == self.trakthistory_link:
                        raise Exception()
                    # if not "/users/me/" in url:
                    #     raise Exception()
                    if not self.idx:
                        self.list = cache.get(self.trakt_list, 0, url, self.trakt_user)
                    else:
                        cache_timeout = cache.timeout(self.trakt_list, url, self.trakt_user)
                        if not cache_timeout or "TRAKTNEXT" in url or "page=" in url:
                            self.list = cache.get(self.trakt_list, 720, url, self.trakt_user)
                            if self.list and self.next_page and self.list[0].get("next"):
                                thread = Thread(target=cache.get,
                                                args=(self.trakt_list, 720, self.list[0].get("next"), self.trakt_user))
                                thread.start()
                        else:
                            if trakt.getActivity() > cache_timeout:
                                raise Exception()
                            else:
                                self.list = cache.get(self.trakt_list, 720, url, self.trakt_user)
                except Exception:
                    self.list = cache.get(self.trakt_list, 0, url, self.trakt_user)
                    if self.list and self.next_page and self.list[0].get("next"):
                        thread = Thread(target=cache.get,
                                        args=(self.trakt_list, 0, self.list[0].get("next"), self.trakt_user))
                        thread.start()

                if "/users/" in url and "/collection/" in url:
                    self.list = sorted(self.list, key=lambda k: utils.title_key(k["title"]))

                # if idx:  #     self.worker()

            elif u in self.tmdb_link:
                if not self.idx:
                    self.list = cache.get(self.tmdb_list, 0, url)
                else:
                    if "/watchlist/" in url or "/favorite/" in url:
                        self.list = cache.get(self.tmdb_list, 0, url)
                    else:
                        self.list = cache.get(self.tmdb_list, 24, url)
                        if self.list and self.next_page and self.list[0].get("next"):
                            thread = Thread(target=cache.get, args=(self.tmdb_list, 24, self.list[0].get("next")))
                            thread.start()

            elif u in self.trakt_link:
                self.list = cache.get(self.trakt_list, 24, url, self.trakt_user)  # if idx:  #     self.worker()
                if self.list and self.next_page and self.list[0].get("next"):
                    thread = Thread(target=cache.get,
                                    args=(self.trakt_list, 24, self.list[0].get("next"), self.trakt_user))
                    thread.start()

            elif u in self.imdb_link and ("/user/" in url or "/list/" in url):
                if not self.idx:
                    self.list = cache.get(self.imdb_list, 0, url)
                else:
                    self.list = cache.get(self.imdb_list, 1, url)  # if idx:  #     self.worker()
                    if self.list and self.next_page and self.list[0].get("next"):
                        thread = Thread(target=cache.get, args=(self.imdb_list, 1, self.list[0].get("next")))
                        thread.start()

            elif u in self.imdb_link:
                self.list = cache.get(self.imdb_list, 24, url)  # if idx:  #     self.worker()
                if self.list and self.next_page and self.list[0].get("next"):
                    thread = Thread(target=cache.get, args=(self.imdb_list, 24, self.list[0].get("next")))
                    thread.start()

            if idx is True and create_directory is True:
                self.movieDirectory(self.list)
            return self.list
        except Exception as e:
            print(e)
            return

    ### WORKER ###
    def worker(self, media_list=[], level=1):
        from threading import Thread
        from resources.lib.indexers.super_info import SuperInfo
        super_info_media_list = []
        # self.meta = []
        if not media_list:
            media_list = self.list
        total = len(media_list)

        # for i in range(0, total):
        #     self.list[i].update({"metacache": False})
        #
        # self.list = metacache.fetch(self.list, self.lang, self.user)
        #
        # for i in range(total):
        #     self.list[i]["metacache"] = False
        #
        # self.list = metacache.fetch(self.list, self.lang, self.user)

        for r in range(0, total, 20):

            threads = {super_info_obj: Thread(target=super_info_obj.get_info, args=(i,)) for i in
                       range(r, min(total, r + 20)) for super_info_obj in
                       (SuperInfo(media_list, self.session, self.lang),)}

            [i.start() for i in threads.values()]
            [i.join() for i in threads.values()]

            for super_info_obj in threads:
                if super_info_obj.meta:
                    super_info_media_list.append(super_info_obj.meta[0].get('item'))

            # if self.meta:  #     metacache.insert(self.meta)

        return super_info_media_list

    ### MOVIE DIR ###
    def movieDirectory(self, items):
        # sys.path.append("D:\PyCharm 2022.1.4\debug-eggs\pydevd-pycharm.egg")
        # import pydevd_pycharm
        # pydevd_pycharm.settrace('localhost', port=5678, stdoutToServer=True, stderrToServer=True)
        if items is None or len(items) == 0:
            sys.exit()

        sysaddon = sys.argv[0]

        syshandle = int(sys.argv[1])

        addonPoster, addonBanner = control.addonPoster(), control.addonBanner()

        addonFanart, settingFanart = control.addonFanart(), control.setting("fanart")

        traktCredentials = trakt.getTraktCredentialsInfo()

        multi_select = []

        try:
            isOld = False
            control.item().getArt("type")
        except:
            isOld = True

        isPlayable = ("true" if "plugin" not in control.infoLabel("Container.PluginName") else "false")

        indicators = (
            playcount.getMovieIndicators(refresh=True) if action == "movies" else playcount.getMovieIndicators())

        playbackMenu = (control.lang(32063) if control.setting("hosts.mode") == "2" else control.lang(32064))

        watchedMenu = (control.lang(32068) if trakt.getTraktIndicatorsInfo() is True else control.lang(32066))

        unwatchedMenu = (control.lang(32069) if trakt.getTraktIndicatorsInfo() is True else control.lang(32067))

        queueMenu = control.lang(32065)

        traktManagerMenu = control.lang(32070)

        nextMenu = control.lang(32053)

        addToLibrary = control.lang(32551)

        addMultiToLibrary = control.lang(32635)

        # TODO: add options, example: label2Mask="[%D]|[%Y]"
        addSortMethod(syshandle, sortMethod=SORT_METHOD_UNSORTED)
        for i in items:
            def has(key):
                val = i.get(key)
                return val and val != "0"

            try:
                label = "{} ({})".format(i.get("label") or i.get("title"), i["year"])
                imdb, tmdb, title, year = (i["imdb"], i["tmdb"], i["originaltitle"], i["year"],)
                sysname = urllib.quote_plus("{} ({})".format(title, year))
                systitle = urllib.quote_plus(title)
                syslocaltitle = urllib.quote_plus(i.get("title"))
                meta = {k: v for k, v in i.items() if not v == "0"}
                meta.update({"imdbnumber": imdb, "code": tmdb})
                #                meta.update({"code": imdb, "imdbnumber": imdb, "imdb_id": imdb})
                #                meta.update({"tmdb_id": tmdb})
                meta.update({"mediatype": "movie"})
                meta.update({"trailer": "%s?action=trailer&name=%s" % (sysaddon, urllib.quote_plus(label))})
                # meta.update({'trailer': 'plugin://script.extendedinfo/?info=playtrailer&&id=%s' % imdb})
                if "duration" not in i:
                    meta.update({"duration": "120"})
                elif i["duration"] == "0":
                    meta.update({"duration": "120"})
                try:
                    meta.update({"duration": str(int(meta["duration"]) * 60)})
                except:
                    pass
                # try:
                #     meta.update({"genre": cleangenre.lang(meta["genre"], self.lang)})
                # except:
                #     pass

                poster = [i[x] for x in ["poster3", "poster", "poster2"] if i.get(x, "0") != "0"]
                poster = poster[0] if poster else addonPoster
                meta["poster"] = poster
                meta = convert(meta)
                sysmeta = urllib.quote_plus(json.dumps(meta))

                url = "{}?action=play&title={}&localtitle={}&year={}&imdb={}&tmdb={}&meta={}&t={}".format(
                    sysaddon, systitle, syslocaltitle, year or "", imdb, tmdb, sysmeta, self.systime, )
                sysurl = urllib.quote_plus(url)

                # path = "{}?action=play&title={}&year={}&imdb={}".format(sysaddon, systitle, year or "", imdb, )

                cm = [
                        ("Znajdź podobne", "ActivateWindow(10025,%s?action=similar&tmdb=%s)" % (sysaddon, tmdb),),
                        (queueMenu, "RunPlugin(%s?action=queueItem)" % sysaddon),
                    ]

                try:
                    overlay = int(playcount.getMovieOverlay(indicators, imdb))
                    if overlay == 7:
                        cm.append((unwatchedMenu, "RunPlugin(%s?action=moviePlaycount&imdb=%s&query=6)" % (sysaddon, imdb),))
                        meta.update({"playcount": 1, "overlay": 7})
                    else:
                        cm.append((watchedMenu, "RunPlugin(%s?action=moviePlaycount&imdb=%s&query=7)" % (sysaddon, imdb),))
                        meta.update({"playcount": 0, "overlay": 6})
                except:
                    pass

                if traktCredentials:
                    cm.append((traktManagerMenu, "RunPlugin(%s?action=traktManager&name=%s&imdb=%s&content=movie)" % (sysaddon, sysname, imdb),))

                cm.append((playbackMenu, "RunPlugin(%s?action=alterSources&url=%s&meta=%s)" % (sysaddon, sysurl, sysmeta),))  # w url jest już meta, więc bez sensu

                if isOld:
                    cm.append((control.lang2(19033), "Action(Info)"))

                cm.append((addToLibrary,
                           "RunPlugin(%s?action=movieToLibrary&name=%s&title=%s&localtitle=%s&year=%s&imdb=%s&tmdb=%s)" % (
                               sysaddon, sysname, systitle, syslocaltitle, year or "", imdb, tmdb),))

                cm.append((addMultiToLibrary, f"RunPlugin({sysaddon}?action=moviesMultiToLibrary&select=multi_select)",))

                cm.append(("EDYTUJ dane do wyszukiwarki", "Container.Update(%s?action=alterSources&url=%s)" % (sysaddon, sysurl+"%26customTitles%3D1"),))

                item = control.item(label=label)

                art = {}
                art.update({"icon": poster, "thumb": poster, "poster": poster})

                art["fanart"] = i["fanart"] if settingFanart == 'true' and has("fanart") else addonFanart
                art["landscape"] = i["landscape"] if has("landscape") else art["fanart"]
                art["banner"] = i["banner"] if has("banner") else addonBanner

                for key in ("clearlogo", "clearart"):
                    if has(key):
                        art[key] = i[key]

                vtag = item.getVideoInfoTag()
                item.setArt(art)
                item.addContextMenuItems(cm)
                item.setProperty("IsPlayable", isPlayable)
                castwiththumb = i.get("castwiththumb")
                if castwiththumb:
                    castwiththumb = [Actor(**a) for a in castwiththumb]
                    vtag.setCast(castwiththumb)
                item.setInfo(type="Video", infoLabels=control.metadataClean(meta))
                item.setProperty("imdb_id", imdb)
                item.setProperty("tmdb_id", tmdb)
                try:
                    vtag.setUniqueID("imdb", imdb)
                    vtag.setUniqueID("tmdb", tmdb)
                except:
                    pass

                vtag.addVideoStream(VideoStreamDetail(codec="h264"))
                isFolder = False if control.setting("hosts.mode") == "0" else True

                control.addItem(handle=syshandle, url=url, listitem=item, isFolder=isFolder)
            except Exception as exc:
                import traceback
                # print(f'EXCEPTION: {exc!r}\n{traceback.format_exc()}', file=sys.stderr)  # stderr is logged as ERROR
                print(f'EXCEPTION: {exc!r}\n{traceback.format_exc()}')  # default (stdout) is logged as DEBUG
                pass

            multi_select.append(
                {"title": i["originaltitle"], "title_multi": i["title"], "year": i["year"], "imdb": i["imdb"],
                 "tmdb": i["tmdb"], })

        try:
            url = items[0]["next"]
            if url == "":
                raise Exception()

            icon = control.addonNext()
            addonLandscape = control.addonLandscape()
            url = "{}?action=moviePage&url={}".format(sysaddon, urllib.quote_plus(url))

            item = control.item(label=nextMenu)
            item.setArt({"icon": icon, "thumb": icon, "poster": icon, "banner": icon,
                         "fanart": addonFanart, "landscape": addonLandscape})
            control.addItem(handle=syshandle, url=url, listitem=item, isFolder=True)
        except:
            pass
        if meta:
            cache.cache_insert("multi_select", repr(multi_select))
        control.content(syshandle, "movies")
        control.directory(syshandle, cacheToDisc=True)
        views.setView("movies")

    ### FOLDER ###
    def addDirectory(self, items, queue=False):
        if items is None or len(items) == 0:
            sys.exit()

        sysaddon = sys.argv[0]

        syshandle = int(sys.argv[1])

        addonFanart, addonThumb, artPath = (control.addonFanart(), control.addonThumb(), control.artPath(),)

        queueMenu = control.lang(32065)

        playRandom = control.lang(32535)

        addToLibrary = control.lang(32551)

        for i in items:
            try:
                name = i["name"]

                plot = i.get("plot") or "[CR]"

                if i["image"].startswith("http"):
                    thumb = i["image"]
                elif artPath is not None:
                    thumb = os.path.join(artPath, i["image"])
                else:
                    thumb = addonThumb

                url = "{}?action={}".format(sysaddon, i["action"])
                try:
                    url += "&url=%s" % urllib.quote_plus(i["url"])
                except:
                    pass

                cm = [(playRandom,
                       "RunPlugin(%s?action=random&rtype=movie&url=%s)" % (sysaddon, urllib.quote_plus(i["url"])),)]

                if queue:
                    cm.append((queueMenu, "RunPlugin(%s?action=queueItem)" % sysaddon))

                try:
                    cm.append((addToLibrary, "RunPlugin(%s?action=moviesToLibrary&url=%s)" % (
                        sysaddon, urllib.quote_plus(i["context"])),))
                except:
                    pass

                item = control.item(label=name)
                vtag = item.getVideoInfoTag()

                item.setArt({"icon": thumb, "thumb": thumb, "poster": thumb, "fanart": addonFanart, })
                vtag.setPlot(plot)

                item.addContextMenuItems(cm)

                control.addItem(handle=syshandle, url=url, listitem=item, isFolder=True)
            except:
                pass

        control.content(syshandle, "addons")
        control.directory(syshandle, cacheToDisc=True)
