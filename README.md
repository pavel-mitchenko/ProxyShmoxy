<p align="center">
  <img src="/logo.png" alt="ProxyShmoxy Logo" width="200"/>
</p>

# ProxyShmoxy

**ProxyShmoxy** is a lightweight and transparent solution for proxying traffic from specific hosts through your own server. It does not interfere with VPNs or other proxy services on your PC. It consists of two applications: **ProxyShmoxy.Agent** and **ProxyShmoxy.Server**.

## ProxyShmoxy.Agent

Agent runs on your local machine to manage host-level proxying. It patches the `hosts` file, redirecting specified hosts to localhost, listens on the HTTPS port (443), and proxies the traffic through your **ProxyShmoxy.Server**. All changes to the `hosts` file are automatically reverted when the program exits.

## ProxyShmoxy.Server

Server runs on a server machine to proxy the traffic from agents to the internet. Just deploy it on any hosting service of your choice, for example, Azure Web App.

