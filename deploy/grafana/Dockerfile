FROM grafana/grafana-oss:13.0.2
USER root
COPY crosshair.css /usr/share/grafana/public/crosshair.css
RUN sed -i '/<\/head>/i\    <link rel="stylesheet" href="public/crosshair.css">' /usr/share/grafana/public/views/index.html
USER 472
