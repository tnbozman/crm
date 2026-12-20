FROM mcr.microsoft.com/devcontainers/dotnet:10.0

# OS tools: make, jq, unzip, psql (postgresql-client, for make doctor, post-create and the module check)
RUN apt-get update && export DEBIAN_FRONTEND=noninteractive \
    && apt-get install -y --no-install-recommends make jq unzip curl gnupg2 postgresql-client \
    && rm -rf /var/lib/apt/lists/*

# actionlint (pinned and checksum-verified) for make lint (S0-10)
COPY scripts/tools/install-actionlint.sh /tmp/install-actionlint.sh
RUN bash /tmp/install-actionlint.sh /usr/local/bin && rm /tmp/install-actionlint.sh

# zizmor (pinned and checksum-verified) for make lint (S2A-2)
COPY scripts/tools/install-zizmor.sh /tmp/install-zizmor.sh
RUN bash /tmp/install-zizmor.sh /usr/local/bin && rm /tmp/install-zizmor.sh

# gitleaks (pinned and checksum-verified) for make secret-scan (S2A-2)
COPY scripts/tools/install-gitleaks.sh /tmp/install-gitleaks.sh
RUN bash /tmp/install-gitleaks.sh /usr/local/bin && rm /tmp/install-gitleaks.sh

# Warm the NuGet cache so the first restore is offline-fast.
# Copy only the central package files; a warm-up project is added in S0-2 once
# Directory.Packages.props is finalized and all package versions are known.
