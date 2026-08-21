# 1. Hosting, persistence and identity

Date: 2026-08-15

Status: accepted

## Context

Modron must run at no cost for one household. The user relies on Gmail and
Google Tasks, and those integrations are wanted later. The team has experience
with Terraform, AWS and GitHub Pages, and no strong prior experience with Google
Cloud.

## Decision

1. The client is a Blazor WebAssembly application, published as static files to
   Firebase Hosting.
2. The API is an ASP.NET Core container on Cloud Run.
3. Data goes to Firestore in native mode.
4. Identity is Google OpenID Connect, with a development only mock scheme for
   local work.
5. Every one of these choices sits behind an interface that the application
   layer owns.

## Reason

Google Cloud is chosen over AWS because the later integrations are Google
services, and because Firestore, Cloud Run and Firebase Hosting each have a free
allowance that covers one household. A WebAssembly client avoids the server side
circuit of Blazor Server, which would break on a Cloud Run cold start.

## Consequence

1. The team learns Google Cloud. Terraform still applies.
2. A cold start on the API delays the first request. The static client remains
   usable while the API starts.
3. Firestore is a document store. Queries that cross a party are not supported,
   which matches the security model.
4. The repository interfaces are tested by one shared contract suite, so that a
   later move to a relational store is a new project and not a rewrite.
