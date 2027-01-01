# Low Pressure Zone

[Low Pressure Zone](https://lowpressurezone.com) is an online radio and DJing site focused on communities rather than
hosting strong performers. Think of it as an online version of you and your friends spinning tunes in the garage rather
than an online version of a concert. The name comes from a [Clubroot song](https://www.youtube.com/watch?v=0nctcPI-_nI)
that I used to use as a set opener.

## Table of Contents

- [History](#history)
- [Technical information](#technical-information)
    - [Top level](#top-level)
    - [Client](#client)
    - [Server](#server)
- [Contributing](#contributing)

## History

Around ~2012 or so, some members of the /r/realdubstep subreddit took it upon themselves to set up weekly streaming
events for community members to participate in (subreddit get-togethers, basically). This was called C9 (or Clouwdnine)
and was run through a simple website. People would show up in the chat, one person would send audio and people would
listen directly from the server.

Eventually this gained traction and people wanted to do more than just the weekly shows, so they set up a soundclash
event. Two DJs/producers would take turns streaming audio over an hour and a half, spinning for three rounds, 15 minutes
each per round. After each round, there would be a vote in the chat and by the end of it you had a "winner" of that
soundclash. This caught the attention of FatKidOnFire, which eventually led to a soundclash event between C9 and FKOF.

I discovered C9 in 2013 and after becoming involved in the community, I was given the chance to contribute to the site.
The site was a home for me, a third space that shaped many experiences of my life since I found it. However, I had to
leave C9 behind in 2016. The last shows on C9 took place in 2017 after a script for automating Google Sheets scheduling
stopped working.

Low Pressure Zone is the successor to Clouwdnine, and is built with the same spirit of community in mind. I wanted to
create a space where people can share their productions, discover new tunes, and connect with others who share their
passion for soundsystem culture music.

## Technical information

Low Pressure Zone is a web application. The server is a VPS which, alongside a managed database, serves all consumers of
the application. The VPS hosts the static client files, the site API, and an Icecast instance where DJs can test their
stream setup and audio quality. Another VPS hosts AzuraCast, the main radio portion of the site.

### Top level

The top level of the repository contains a `package.json` that is used for executing different repository commands. In
the `tools` folder are a couple of deployment scripts to be run on the VPS when upgrading, and a `docker` directory
containing all the needed volume directories and environment setup for the app. A `docker-compose.yml` file makes
setting up the app for development straightforward. These tools can all be accessed simply at the top level using the
provided `npm run` commands in the top-level `package.json` file.

### Client

The client is a VueJS application written using Typescript and SCSS. The client app is held in the `src/client` folder,
with separate directories for API functions, UI components, composable functions, stores, utility functions, and
validation. The components are organized by use case; shared components reside in one of the subdirectories there, while
all route-specific components are held in `src/components/views`. Packages are managed with Yarn 4. PrimeVue is used as
a component library, with a custom form layout and validation setup used for making form management simpler.

### Server

The server component is a .NET application utilizing AspNetCore. The API services the client app,
including identity management, scheduling, news, and prerecorded DJ set uploads. The API also holds some admin-specific
endpoints used for disconnecting DJs from the radio and doing other management of the AzuraCast deployment.

FastEndpoints is used for building out API endpoints. Entity Framework Core is used for database interaction and
migrations. Quarts.NET is used to manage scheduled and delayed tasks.

### Discord bot

Use `/rs message:glow1:wave2:hello` to post a RuneScape-style GIF. The message is limited to 160 characters,
including effect prefixes. Prefixes are case-insensitive, may be combined in any order, and the last color or motion
prefix wins:

- Colors: `yellow:`, `red:`, `green:`, `cyan:`, `purple:`, `white:`, `flash1:`–`flash3:`, and `glow1:`–`glow3:`.
- Motions: `wave:`, `wave2:`, `shake:`, `scroll:`, and `slide:`.

Without prefixes, the GIF uses yellow text, no motion, medium size, and a stone background. Only one GIF can be
generated at a time; other requests receive a temporary busy response. GIFs over 8 MiB and characters missing from
the bundled DejaVu Sans Bold font are rejected. The font and rasterizer differ from the original browser generator,
so the appearance is similar rather than pixel-identical. The font and native rendering libraries are included in
the published application; no browser, external GIF service, or separately installed font is required.

### Deployment

A new version is published and archived whenever a tag is pushed to the repository. This archive is downloaded from the
server and the old version of the application is replaced with the new one. CD would be possible, but I don't love
keeping deploy keys or other secrets items in the Github pipeline with how many supply chain attacks have happened
lately in the Javascript world. This strategy minimizes risk on a site where two minutes of downtime is acceptable.

## Contributing

The code is available to fork, and development setup information can be found in DEVELOPMENT.md. If you are interested
in working on the site, please reach out to me.

If you want to support me and the site maintenance, feel free to make a donation at https://coff.ee/phlank :)

