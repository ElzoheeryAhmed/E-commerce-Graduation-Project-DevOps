resource "aws_ecr_repository" "ecommerce_repo" {
  name                 = var.project_name
  image_tag_mutability = "IMMUTABLE_WITH_EXCLUSION"
  force_delete         = true

  image_tag_mutability_exclusion_filter {
    filter      = "latest*"
    filter_type = "WILDCARD"
  }

  // Enable image scanning on push
  //It is a basic scan, scans every pushed image for known vulnerabilities
  image_scanning_configuration {
    scan_on_push = true
  }

  encryption_configuration {
    encryption_type = "AES256"
  }

}


resource "aws_ecr_lifecycle_policy" "ecommerce_repo_lifecycle" {
  repository = aws_ecr_repository.ecommerce_repo.name

  policy = jsonencode({
    rules = [{
      rulePriority = 1
      description  = "Keep the newest 30 images, whatever their tags"
      selection = {
        tagStatus   = "any"
        countType   = "imageCountMoreThan"
        countNumber = 30
      }
      action = { type = "expire" }
    }]
  })
}
