window.hikeConnectMaps = {
    _maps: {},

    _tileUrl: 'https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png',
    _attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>',

    show: function (elementId, lat, lon, interactive, dotNetRef) {
        var element = document.getElementById(elementId);
        if (!element || !window.L) {
            return false;
        }

        this.destroy(elementId);

        var map = L.map(element, { scrollWheelZoom: false }).setView([lat, lon], 11);

        if (map.attributionControl) {
            map.attributionControl.setPrefix(
                '<a href="https://leafletjs.com" title="A JavaScript library for interactive maps" target="_blank" rel="noopener">Leaflet</a>'
            );
        }

        L.tileLayer(this._tileUrl, {
            maxZoom: 19,
            attribution: this._attribution
        }).addTo(map);

        var marker = L.marker([lat, lon]).addTo(map);

        if (interactive && dotNetRef) {
            map.on('click', function (event) {
                marker.setLatLng(event.latlng);
                dotNetRef.invokeMethodAsync('SetLocationFromMap', event.latlng.lat, event.latlng.lng);
            });
        }

        this._maps[elementId] = map;
        return true;
    },

    destroy: function (elementId) {
        var map = this._maps[elementId];
        if (map) {
            map.remove();
            delete this._maps[elementId];
        }
    }
};
