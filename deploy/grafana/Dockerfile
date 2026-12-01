FROM grafana/grafana-oss:13.0.2
USER root
COPY crosshair.css /usr/share/grafana/public/crosshair.css
COPY set-layout.js /usr/share/grafana/public/set-layout.js
RUN sed -i '/<\/head>/i\    <script defer src="public/set-layout.js"></script>' /usr/share/grafana/public/views/index.html
RUN sed -i '/<\/head>/i\    <link rel="stylesheet" href="public/crosshair.css">' /usr/share/grafana/public/views/index.html
USER 472
