"""
    FanFilm Add-on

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
import os
import re
import shutil
import zipfile

import requests
import xbmc
import xbmcaddon
import xbmcgui
import xbmcvfs


class PtwModuleChecker:
    def __init__(self):
        self.addonName = "script.module.ptw"
        self.ptwModuleLink = "https://raw.githubusercontent.com/fanfilm/repository.fanfilm/master/zips19/addons.xml"
        self.ptwModuleLinkZip = f"https://github.com/fanfilm/repository.fanfilm/raw/master/zips19/{self.addonName}/{self.addonName}-{self.getOfficialPtwModuleVersion()}.zip"
        self.OfficialVersion = self.getOfficialPtwModuleVersion()
        self.LocalVersion = self.getInstalledPtwModuleVersion()

    def getOfficialPtwModuleVersion(self):
        try:
            content = requests.get(self.ptwModuleLink, verify=False, timeout=10).text
            ptwModuleUrlVersion = re.findall(r"PTW Module\" version=\"(.*?)\"", content)[0]
            return ptwModuleUrlVersion
        except Exception as e:
            xbmc.log("[PLUGIN.VIDEO.FANFILM] Can't get ptw  version from official repo", xbmc.LOGERROR, )
            xbmc.log(f"[PLUGIN.VIDEO.FANFILM] {e}")
            return

    def getInstalledPtwModuleVersion(self):
        try:
            self.setPtwModule(enabled=True)
            ptwModuleAddon = xbmcaddon.Addon(self.addonName)
            ptwModuleAddonVersion = ptwModuleAddon.getAddonInfo("version")
            return ptwModuleAddonVersion
        except Exception as e:
            xbmc.log("[PLUGIN.VIDEO.FANFILM] Can't get ptw version from kodi installation", xbmc.LOGERROR, )
            xbmc.log(f"[PLUGIN.VIDEO.FANFILM] {e}", xbmc.LOGERROR)
            return "0.0.0"

    def checkVersion(self):
        if self.OfficialVersion and self.LocalVersion != self.OfficialVersion:
            dialog = xbmcgui.Dialog()
            ret = dialog.yesno("Niekompatybilna wersja zależności",
                "Chcesz zaktualizować zależność PTW Module do najnowszej wersji? Aktualna wersja jest niezbędna do prawidłowego działania FanFilm. Będzie to wymagać ponownego uruchomienia Kodi", )
            if ret:
                self.removePtwModule()
                self.installPtwModule()
            else:
                return
        else:
            return

    def installPtwModule(self):
        unzipPath = xbmcvfs.translatePath("special://home/addons/")
        zipPath = self.download_file(self.ptwModuleLinkZip)
        self.unzip_addon(zipPath, unzipPath)
        self.closeKodi()

    def removePtwModule(self):
        addonPath = xbmcvfs.translatePath("special://home/addons/script.module.ptw")
        if os.path.isdir(addonPath):
            self.setPtwModule(enabled=False)
            shutil.rmtree(addonPath, ignore_errors=True)

    def removeZipFile(self):
        zipFilePath = xbmcvfs.translatePath(f"special://home/addons/script.module.ptw-{self.OfficialVersion}.zip")
        os.remove(zipFilePath)

    def download_file(self, url):
        try:
            localFileName = url.split("/")[-1]
            addonsDirectory = xbmcvfs.translatePath("special://home/addons/")
            with requests.get(url, stream=True) as r:
                r.raise_for_status()
                with open(os.path.join(addonsDirectory, localFileName), "wb") as f:
                    for chunk in r.iter_content(chunk_size=8192):
                        f.write(chunk)
            return os.path.join(addonsDirectory, localFileName)
        except Exception as e:
            xbmc.log("[PLUGIN.VIDEO.FANFILM] Downloading addon fails", xbmc.LOGERROR)
            xbmc.log(f"[PLUGIN.VIDEO.FANFILM] {e}", xbmc.LOGERROR)
            return

    def unzip_addon(self, path_to_zip_file, directory_to_extract_to):
        try:
            if not os.path.exists(directory_to_extract_to):
                os.makedirs(directory_to_extract_to)
            with zipfile.ZipFile(path_to_zip_file, "r") as zip_ref:
                zip_ref.extractall(directory_to_extract_to)
            self.removeZipFile()
        except Exception as e:
            xbmc.log("[PLUGIN.VIDEO.FANFILM] Unpacking addon fails", xbmc.LOGERROR)
            xbmc.log(f"[PLUGIN.VIDEO.FANFILM] {e}", xbmc.LOGERROR)
            return

    def closeKodi(self):
        choice = xbmcgui.Dialog().ok("Zamknięcie", "Teraz Kodi zostanie zamknięte aby zatwierdzić zmiany")
        if choice == 1:
            os._exit(1)
        else:
            xbmc.executebuiltin("Action(Close)")

    def setPtwModule(self, enabled=True):
        if enabled:
            xbmc.executeJSONRPC(
                f'{{"jsonrpc":"2.0","method":"Addons.SetAddonEnabled","id":7,"params":{{"addonid": "{self.addonName}","enabled":true}}}}')
        else:
            xbmc.executeJSONRPC(
                f'{{"jsonrpc":"2.0","method":"Addons.SetAddonEnabled","id":7,"params":{{"addonid": "{self.addonName}","enabled":false}}}}')


class ResolveUrlChecker:
    def __init__(self):
        self.addonName = "script.module.resolveurl"
        self.resolveUrlLink = ("https://raw.githubusercontent.com/Gujal00/smrzips/master/addons.xml")
        self.resolveUrlLinkZip = f"https://raw.githubusercontent.com/Gujal00/smrzips/master/zips/{self.addonName}/{self.addonName}-{self.getOfficialResolveUrlVersion()}.zip"
        self.OfficialVersion = self.getOfficialResolveUrlVersion()
        self.LocalVersion = self.getInstalledResolveUrlVersion()

    def getOfficialResolveUrlVersion(self):
        try:
            content = requests.get(self.resolveUrlLink, verify=False, timeout=10).text
            resolveUrlVersion = re.findall(r"ResolveURL\" version=\"(.*?)\"", content)[0]
            return resolveUrlVersion
        except Exception as e:
            xbmc.log("[SCRIPT.MODULE.PTW] Can't get resolveUrl version from official repo", xbmc.LOGERROR, )
            xbmc.log(f"[SCRIPT.MODULE.PTW] {e}")
            return

    def getInstalledResolveUrlVersion(self):
        try:
            self.setResolveUrl(enabled=True)
            resolveUrlAddon = xbmcaddon.Addon(self.addonName)
            resolveUrlAddonVersion = resolveUrlAddon.getAddonInfo("version")
            return resolveUrlAddonVersion
        except Exception as e:
            xbmc.log("[SCRIPT.MODULE.PTW] Can't get resolveUrl version from kodi installation", xbmc.LOGERROR, )
            xbmc.log(f"[SCRIPT.MODULE.PTW] {e}", xbmc.LOGERROR)
            return "0.0.0"

    def checkVersion(self):
        if self.OfficialVersion and self.LocalVersion != self.OfficialVersion:
            dialog = xbmcgui.Dialog()
            ret = dialog.yesno("Niekompatybilna wersja zależności",
                "Chcesz zaktulizować zależność ResolveURL do najnowszej wersji? Będzie to wymagać ponownego uruchomienia Kodi", )
            if ret:
                self.removeResolveUrl()
                self.installResolveUrl()
            else:
                return
        else:
            return

    def installResolveUrl(self):
        unzipPath = xbmcvfs.translatePath("special://home/addons/")
        zipPath = self.download_file(self.resolveUrlLinkZip)
        self.unzip_addon(zipPath, unzipPath)
        self.closeKodi()

    def removeResolveUrl(self):
        addonPath = xbmcvfs.translatePath("special://home/addons/script.module.resolveurl")
        if os.path.isdir(addonPath):
            self.setResolveUrl(enabled=False)
            shutil.rmtree(addonPath, ignore_errors=True)

    def removeZipFile(self):
        zipFilePath = xbmcvfs.translatePath(
            f"special://home/addons/script.module.resolveurl-{self.OfficialVersion}.zip")
        os.remove(zipFilePath)

    def download_file(self, url):
        try:
            localFileName = url.split("/")[-1]
            addonsDirectory = xbmcvfs.translatePath("special://home/addons/")
            with requests.get(url, stream=True) as r:
                r.raise_for_status()
                with open(os.path.join(addonsDirectory, localFileName), "wb") as f:
                    for chunk in r.iter_content(chunk_size=8192):
                        f.write(chunk)
            return os.path.join(addonsDirectory, localFileName)
        except Exception as e:
            xbmc.log("[SCRIPT.MODULE.PTW] Downloading addon fails", xbmc.LOGERROR)
            xbmc.log(f"[SCRIPT.MODULE.PTW] {e}", xbmc.LOGERROR)
            return

    def unzip_addon(self, path_to_zip_file, directory_to_extract_to):
        try:
            if not os.path.exists(directory_to_extract_to):
                os.makedirs(directory_to_extract_to)
            with zipfile.ZipFile(path_to_zip_file, "r") as zip_ref:
                zip_ref.extractall(directory_to_extract_to)
            self.removeZipFile()
        except Exception as e:
            xbmc.log("[SCRIPT.MODULE.PTW] Unpacking addon fails", xbmc.LOGERROR)
            xbmc.log(f"[SCRIPT.MODULE.PTW] {e}", xbmc.LOGERROR)
            return

    def closeKodi(self):
        choice = xbmcgui.Dialog().ok("Zamknięcie", "Teraz Kodi zostanie zamknięte aby zatwierdzić zmiany")
        if choice == 1:
            os._exit(1)
        else:
            xbmc.executebuiltin("Action(Close)")

    def setResolveUrl(self, enabled=True):
        if enabled:
            xbmc.executeJSONRPC(
                f'{{"jsonrpc":"2.0","method":"Addons.SetAddonEnabled","id":7,"params":{{"addonid": "{self.addonName}","enabled":true}}}}')
        else:
            xbmc.executeJSONRPC(
                f'{{"jsonrpc":"2.0","method":"Addons.SetAddonEnabled","id":7,"params":{{"addonid": "{self.addonName}","enabled":false}}}}')
