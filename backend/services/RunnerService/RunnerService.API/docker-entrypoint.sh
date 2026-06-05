#!/usr/bin/env bash
set -euo pipefail

prepare_kubeconfig() {
  local template_path="${MINIKUBE_KUBECONFIG_TEMPLATE:-/root/.kube-host/config}"
  local target_dir="/root/.kube"
  local target_path="${KUBECONFIG:-${target_dir}/config}"

  mkdir -p "${target_dir}"

  if [[ -f "${template_path}" ]]; then
    sed -E \
      -e 's#[A-Za-z]:\\Users\\[^\\]+\\\.minikube#/root/.minikube#g' \
      -e 's#\\#/#g' \
      -e 's#https://127\.0\.0\.1:#https://host.docker.internal:#g' \
      "${template_path}" > "${target_path}"
    export KUBECONFIG="${target_path}"
    echo "Prepared kubeconfig at ${target_path}"
  else
    echo "Kubeconfig template not found at ${template_path}, continuing without rewrite"
  fi
}

preload_runner_images() {
  if [[ "${PRELOAD_RUNNER_IMAGES:-false}" != "true" ]]; then
    return
  fi

  local images_root="/app/runner-images"
  local languages=(dotnet node python go rust cpp)

  if [[ ! -d "${images_root}" ]]; then
    echo "Runner images directory ${images_root} not found, skipping preload"
    return
  fi

  for lang in "${languages[@]}"; do
    local image_name="devcloud-${lang}:latest"
    local dockerfile_path="${images_root}/${lang}/Dockerfile"
    local build_context="${images_root}/${lang}"
    local run_script_source="${images_root}/run.sh"
    local run_script_target="${build_context}/run.sh"

    if [[ ! -f "${dockerfile_path}" ]]; then
      echo "Dockerfile for ${lang} not found, skipping"
      continue
    fi

    if [[ -f "${run_script_source}" ]]; then
      cp "${run_script_source}" "${run_script_target}"
    fi

    echo "Building ${image_name}..."
    docker build -t "${image_name}" -f "${dockerfile_path}" "${build_context}"

    echo "Loading ${image_name} into minikube..."
    if ! minikube image load "${image_name}"; then
      echo "Failed to load ${image_name} into minikube, continuing"
    fi

    rm -f "${run_script_target}"
  done
}

prepare_kubeconfig
preload_runner_images

exec dotnet RunnerService.API.dll
